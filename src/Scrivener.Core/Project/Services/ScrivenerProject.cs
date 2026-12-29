using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Common.Models;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Rtf.Abstractions;
using Scrivener.Core.Rtf.Models;

namespace Scrivener.Core.Project.Services;

/// <summary>
/// Read-only <c>.scriv</c> project: its binder and the files of its documents. Both refresh themselves
/// when the modification time or the size of a file changes.
/// </summary>
public sealed class ScrivenerProject
{
    private readonly Lock _gate = new();
    private readonly ProjectFiles _files;
    private readonly IScrivxParser _scrivx;
    private readonly IRtfDocumentReader _rtf;
    private readonly ICommentsParser _comments;
    private readonly IXmlLoader _xml;
    private readonly IProjectNames _names;
    private readonly IScrivenerIds _ids;

    private sealed record Binder(ScrivxContent Content, ILookup<string, BinderItem> ById);

    internal ScrivenerProject(
        string directory, string scrivxPath, ProjectFiles files, ProjectSnapshots snapshots, IScrivxParser scrivx, IRtfDocumentReader rtf,
        ICommentsParser comments, IXmlLoader xml, IProjectNames names, IScrivenerIds ids)
    {
        ArgumentNullException.ThrowIfNull(directory);
        ArgumentNullException.ThrowIfNull(scrivxPath);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(snapshots);
        ArgumentNullException.ThrowIfNull(scrivx);
        ArgumentNullException.ThrowIfNull(rtf);
        ArgumentNullException.ThrowIfNull(comments);
        ArgumentNullException.ThrowIfNull(xml);
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(ids);

        DirectoryPath = directory;
        ScrivxPath = scrivxPath;
        Snapshots = snapshots;
        _files = files;
        _scrivx = scrivx;
        _rtf = rtf;
        _comments = comments;
        _xml = xml;
        _names = names;
        _ids = ids;
        Load();
    }

    public string DirectoryPath { get; }

    public string ScrivxPath { get; }

    /// <summary>The versions of documents that the author saved in Scrivener.</summary>
    public ProjectSnapshots Snapshots { get; }

    /// <summary>Permanent project identifier assigned by Scrivener. A copy of the project has the same one.</summary>
    public string Identifier => Load().Content.Identifier;

    public string Name => Path.GetFileNameWithoutExtension(DirectoryPath);

    public IReadOnlyList<BinderItem> Roots => Load().Content.Roots;

    public ProjectDefinitions Definitions => Load().Content.Definitions;

    /// <summary>All items in binder order, without the trash.</summary>
    public IEnumerable<BinderItem> Items() => ItemsWithTrash().Where(i => !i.IsInTrash);

    /// <summary>All items in binder order, including the trash.</summary>
    public IEnumerable<BinderItem> ItemsWithTrash() => Roots.SelectMany(r => r.SelfAndDescendants());

    /// <summary>
    /// The items of a scope: <c>all</c> or nothing = the whole project without the trash, <c>draft</c> = the manuscript,
    /// <c>research</c> = the research, anything else = the UUID, title or path of a folder, with what lies below it.
    /// </summary>
    public IEnumerable<BinderItem> ItemsIn(string? scope) => scope?.Trim().ToUpperInvariant() switch
    {
        null or "" or "ALL" => Items(),
        "DRAFT" => Items().Where(i => i.IsInDraft),
        "RESEARCH" => Items().Where(i => i.Root.Type == BinderItemTypes.Research),
        _ => Find(scope).SelfAndDescendants(),
    };

    /// <summary>The item with this UUID, also when it lies in the trash; <c>null</c> when the binder has none. The first one when the binder repeats a UUID.</summary>
    public BinderItem? FindById(string id) => Load().ById[id].FirstOrDefault();

    /// <summary>Finds an item by UUID, full binder path or title. An ambiguous reference is an error that lists the candidates.</summary>
    public BinderItem Find(string reference)
    {
        var key = reference.Trim().Trim('/').Normalize(NormalizationForm.FormC);
        if (key.Length == 0)
        {
            throw new ScrivenerException("Give the UUID, title or path of a document.");
        }

        var binder = Load();
        var all = binder.Content.Items.ToList();
        List<BinderItem> matches = [.. binder.ById[key]];
        if (matches.Count == 0)
        {
            matches = all.FindAll(i => Same(i.Path));
        }

        if (matches.Count == 0)
        {
            matches = all.FindAll(i => Same(i.Title));
            if (matches.Exists(i => !i.IsInTrash))
            {
                matches.RemoveAll(i => i.IsInTrash);
            }
        }

        return matches.Count switch
        {
            1 => matches[0],
            0 => throw new ScrivenerException($"Document “{reference}” not found. Use {ToolNames.GetBinder} to see titles and UUIDs."),
            _ => throw new ScrivenerException(
                $"“{reference}” matches {matches.Count} items. Give a UUID:\n" +
                string.Join('\n', matches.Take(20).Select(m => $"- {m.Id}  {m.Path}"))),
        };

        bool Same(string value) => _names.Same(value, key);
    }

    /// <summary>Where a file lies on the disk, given the way a change names it: relative to the project directory, with <c>/</c>.</summary>
    public string FullPath(string relative) => Path.Combine([DirectoryPath, .. relative.Split('/')]);

    /// <summary>Project styles; an empty set when the file does not exist.</summary>
    public StyleSheet Styles =>
        _files.Read(Path.Combine(DirectoryPath, "Files", "styles.xml"), b => StyleSheet.Parse(_xml.Load(b)), "styles.xml") ?? StyleSheet.Empty;

    public RtfDocument ReadContent(BinderItem item) => Cached(item, "content.rtf", b =>
    {
        // Style numbers in the content only make sense together with content.styles, which Scrivener saves along with it.
        var ids = Cached(item, "content.styles", StyleSheet.ParseIds) ?? [];
        return _rtf.Read(b, Styles.Resolver(ids));
    }) ?? RtfDocument.Empty;

    public RtfDocument ReadNotes(BinderItem item) => Cached(item, "notes.rtf", b => _rtf.Read(b)) ?? RtfDocument.Empty;

    public string ReadSynopsis(BinderItem item) =>
        (Cached(item, "synopsis.txt", b => Encoding.UTF8.GetString(b).TrimStart('\uFEFF').ReplaceLineEndings("\n")) ?? "").Trim();

    public IReadOnlyDictionary<string, DocumentComment> ReadComments(BinderItem item) =>
        Cached(item, "content.comments", b => _comments.Parse(_xml.Load(b).Root)) ?? [];

    /// <summary>A file of the document. The UUID comes from the binder file and becomes a directory name, so it has to prove to be one.</summary>
    private T? Cached<T>(BinderItem item, string fileName, Func<byte[], T> parse)
        where T : class
    {
        return !_ids.IsValid(item.Id)
            ? null
            : _files.Read(FullPath(item.DataFile(fileName)), parse, $"{fileName} of document “{item.Title}”");
    }

    private Binder Load()
    {
        lock (_gate)
        {
            return _files.Read(ScrivxPath, Parse, ".scrivx file") ?? throw new ScrivenerException($"The project file is gone: {ScrivxPath}");
        }

        Binder Parse(byte[] content)
        {
            var binder = _scrivx.Parse(content);
            return new Binder(binder, binder.Items.ToLookup(i => i.Id, StringComparer.OrdinalIgnoreCase));
        }
    }
}