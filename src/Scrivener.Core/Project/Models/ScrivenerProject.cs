using System.Collections.Concurrent;
using System.Text;
using System.Xml;
using System.Xml.Linq;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.IO.Services;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Rtf.Models;
using Scrivener.Core.Text.Services;


namespace Scrivener.Core.Project.Models;

/// <summary>
/// Read-only <c>.scriv</c> project. The binder state and document content refresh themselves
/// when the modification time or the size of a file changes.
/// </summary>
public sealed class ScrivenerProject
{
    private const int ReadAttempts = 5;
    private const string SnapshotsSuffix = ".snapshots";

    private readonly Lock _gate = new();
    private readonly ConcurrentDictionary<string, (FileStamp Stamp, object Value)> _cache = new();
    private (FileStamp Stamp, Snapshot Value)? _current;

    private readonly record struct FileStamp(DateTime Modified, long Length);

    private sealed record Snapshot(ScrivxContent Content, ILookup<string, BinderItem> ById);

    private ScrivenerProject(string directory, string scrivxPath)
    {
        DirectoryPath = directory;
        ScrivxPath = scrivxPath;
    }

    public string DirectoryPath { get; }

    public string ScrivxPath { get; }

    /// <summary>Permanent project identifier assigned by Scrivener. A copy of the project has the same one.</summary>
    public string Identifier => Load().Content.Identifier;

    public string Name => Path.GetFileNameWithoutExtension(DirectoryPath);

    public IReadOnlyList<BinderItem> Roots => Load().Content.Roots;

    public ProjectDefinitions Definitions => Load().Content.Definitions;

    public static ScrivenerProject Open(string directory)
    {
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        if (!Directory.Exists(full))
        {
            throw new ScrivenerException($"No such project: {full}");
        }

        // The binder of an older project still parses, so without this refusal every document would look empty.
        var files = Path.Combine(full, "Files");
        if (Directory.Exists(Path.Combine(files, "Docs")) && !Directory.Exists(Path.Combine(files, "Data")))
        {
            throw new ScrivenerException(
                "The project uses a format older than Scrivener 3 (text in Files/Docs instead of Files/Data), which this server cannot read. " +
                "Make a copy of the project, open it in Scrivener 3, accept the conversion and close it.");
        }

        var expected = Path.Combine(full, Path.GetFileNameWithoutExtension(full) + ".scrivx");
        var candidates = File.Exists(expected) ? [expected] : Directory.GetFiles(full, "*.scrivx");
        if (candidates.Length != 1)
        {
            throw new ScrivenerException($"The folder {full} should contain one .scrivx file, but it has {candidates.Length}.");
        }

        var project = new ScrivenerProject(full, candidates[0]);
        project.Load();
        return project;
    }

    /// <summary>All items in binder order, without the trash.</summary>
    public IEnumerable<BinderItem> Items() => ItemsWithTrash().Where(i => !i.IsInTrash);

    /// <summary>All items in binder order, including the trash.</summary>
    public IEnumerable<BinderItem> ItemsWithTrash() => Roots.SelectMany(r => r.SelfAndDescendants());

    /// <summary>Finds an item by UUID, full binder path or title. An ambiguous reference is an error that lists the candidates.</summary>
    public BinderItem Find(string reference)
    {
        var key = reference.Trim().Trim('/').Normalize(NormalizationForm.FormC);
        if (key.Length == 0)
        {
            throw new ScrivenerException("Give the UUID, title or path of a document.");
        }

        var snapshot = Load();
        var all = snapshot.Content.Items.ToList();
        List<BinderItem> matches = [.. snapshot.ById[key]];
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
            0 => throw new ScrivenerException($"Document “{reference}” not found. Use get_binder to see titles and UUIDs."),
            _ => throw new ScrivenerException(
                $"“{reference}” matches {matches.Count} items. Give a UUID:\n" +
                string.Join('\n', matches.Take(20).Select(m => $"- {m.Id}  {m.Path}"))),
        };

        bool Same(string value) => string.Equals(value.Normalize(NormalizationForm.FormC), key, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Project styles; an empty set when the file does not exist.</summary>
    public StyleSheet Styles =>
        Cached(Path.Combine(DirectoryPath, "Files", "styles.xml"), StyleSheet.Parse, "styles.xml") ?? StyleSheet.Empty;

    public RtfDocument ReadContent(BinderItem item) => Cached(item, "content.rtf", b =>
    {
        // Style numbers in the content only make sense together with content.styles, which Scrivener saves along with it.
        var ids = Cached(item, "content.styles", StyleSheet.ParseIds) ?? [];
        return RtfDocument.Parse(b, Styles.Resolver(ids));
    }) ?? RtfDocument.Empty;

    public RtfDocument ReadNotes(BinderItem item) => Cached(item, "notes.rtf", b => RtfDocument.Parse(b)) ?? RtfDocument.Empty;

    public string ReadSynopsis(BinderItem item) =>
        (Cached(item, "synopsis.txt", b => Encoding.UTF8.GetString(b).TrimStart('\uFEFF').ReplaceLineEndings("\n")) ?? "").Trim();

    public IReadOnlyDictionary<string, DocumentComment> ReadComments(BinderItem item) =>
        Cached(item, "content.comments", b => ParseComments(LoadXml(b).Root)) ?? [];

    public int CountWords(BinderItem item) => TextTools.CountWords(ReadContent(item).PlainText);

    /// <summary>UUIDs of documents that have a snapshot directory, including those removed from the binder.</summary>
    public IReadOnlyList<string> SnapshotDocumentIds()
    {
        var directory = Path.Combine(DirectoryPath, "Snapshots");
        return Directory.Exists(directory)
            ? [.. Directory.EnumerateDirectories(directory, "*" + SnapshotsSuffix)
                .Select(d => Path.GetFileName(d)[..^SnapshotsSuffix.Length]).Where(IsUuid).Order(StringComparer.OrdinalIgnoreCase)]
            : [];
    }

    /// <summary>Snapshots of a document from the oldest: index entries and files without an entry.</summary>
    public IReadOnlyList<DocumentSnapshot> Snapshots(string documentId)
    {
        if (!IsUuid(documentId) || !Directory.Exists(SnapshotsDirectory(documentId)))
        {
            return [];
        }

        var stamps = Directory.EnumerateFiles(SnapshotsDirectory(documentId), "*.rtf")
            .Select(f => Path.GetFileNameWithoutExtension(f)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var entries = SnapshotEntries(documentId);
        return [.. entries.Select(e => new DocumentSnapshot(documentId, e.Stamp, e.Title, stamps.Contains(e.Stamp)))
            .Concat(stamps.Except(entries.Select(e => e.Stamp), StringComparer.OrdinalIgnoreCase)
                .Select(s => new DocumentSnapshot(documentId, s, null, true)))
            .OrderBy(s => s.Stamp, StringComparer.Ordinal)];
    }

    /// <summary>Finds a snapshot by the identifier from <see cref="DocumentSnapshot.Id"/>.</summary>
    public DocumentSnapshot FindSnapshot(string snapshotId)
    {
        var id = snapshotId.Trim();
        return Snapshots(id.Split('/')[0]).FirstOrDefault(s => string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase))
            ?? throw new ScrivenerException($"Snapshot “{snapshotId}” not found. Use list_snapshots to see the identifiers.");
    }

    public RtfDocument ReadSnapshot(DocumentSnapshot snapshot) =>
        Cached(Path.Combine(SnapshotsDirectory(snapshot.DocumentId), snapshot.Stamp + ".rtf"), b => RtfDocument.Parse(b), $"snapshot {snapshot.Id}")
        ?? throw new ScrivenerException($"Snapshot {snapshot.Id} has an entry in the index, but its content file is missing.");

    public IReadOnlyDictionary<string, DocumentComment> ReadSnapshotComments(DocumentSnapshot snapshot) =>
        SnapshotEntries(snapshot.DocumentId).FirstOrDefault(e => e.Stamp == snapshot.Stamp)?.Comments
        ?? new Dictionary<string, DocumentComment>();

    internal static XDocument LoadXml(byte[] xml)
    {
        using var stream = new MemoryStream(xml);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        return XDocument.Load(reader);
    }

    internal static Dictionary<string, DocumentComment> ParseComments(XElement? container)
    {
        var result = new Dictionary<string, DocumentComment>();
        foreach (var comment in container?.Elements("Comment") ?? [])
        {
            var id = (string?)comment.Attribute("ID") ?? "";
            var text = RtfDocument.Parse(Encoding.Latin1.GetBytes(comment.Value.TrimStart())).PlainText;
            result[id] = new DocumentComment(id, (string?)comment.Attribute("Footnote") == "Yes", text);
        }

        return result;
    }

    /// <summary>The UUID comes from a file and becomes a directory name, so it must be a real GUID.</summary>
    internal static bool IsUuid(string value) => Guid.TryParseExact(value, "D", out _);

    private string SnapshotsDirectory(string documentId) => Path.Combine(DirectoryPath, "Snapshots", documentId + SnapshotsSuffix);

    private SnapshotEntry[] SnapshotEntries(string documentId) =>
        Cached(Path.Combine(SnapshotsDirectory(documentId), "index.xml"), SnapshotIndex.Parse, $"snapshot index of document {documentId}") ?? [];

    private T? Cached<T>(BinderItem item, string fileName, Func<byte[], T> parse)
        where T : class
    {
        return !IsUuid(item.Id)
            ? null
            : Cached(Path.Combine(DirectoryPath, "Files", "Data", item.Id, fileName), parse, $"{fileName} of document “{item.Title}”");
    }

    private T? Cached<T>(string path, Func<byte[], T> parse, string description)
        where T : class
    {
        if (Stamp(path) is not { } stamp)
        {
            return null;
        }

        if (_cache.TryGetValue(path, out var hit) && hit.Stamp == stamp)
        {
            return (T)hit.Value;
        }

        var value = ReadWithRetry(path, parse, description);
        _cache[path] = (stamp, value);
        return value;
    }

    private Snapshot Load()
    {
        lock (_gate)
        {
            var stamp = Stamp(ScrivxPath) ?? throw new ScrivenerException($"The project file is gone: {ScrivxPath}");
            if (_current is { } known && known.Stamp == stamp)
            {
                return known.Value;
            }

            var content = ReadWithRetry(ScrivxPath, ScrivxParser.Parse, ".scrivx file");
            var byId = content.Items.ToLookup(i => i.Id, StringComparer.OrdinalIgnoreCase);
            var snapshot = new Snapshot(content, byId);
            _current = (stamp, snapshot);
            return snapshot;
        }
    }

    private static FileStamp? Stamp(string path)
    {
        var info = new FileInfo(path);
        return info.Exists ? new FileStamp(info.LastWriteTimeUtc, info.Length) : null;
    }

    /// <summary>Scrivener saves every few seconds; a read during a save may hit an incomplete file.</summary>
    private static T ReadWithRetry<T>(string path, Func<byte[], T> parse, string description)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return parse(SharedFile.ReadAllBytes(path));
            }
            catch (Exception e) when (e is IOException or XmlException or InvalidDataException or UnauthorizedAccessException)
            {
                if (attempt == ReadAttempts)
                {
                    throw new ScrivenerException($"Could not read: {description}. {e.Message}", e);
                }

                Thread.Sleep(50 * attempt);
            }
        }
    }
}