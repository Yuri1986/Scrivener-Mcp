using System.Text;
using System.Text.RegularExpressions;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.IO.Services;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Rtf.Abstractions;
using Scrivener.Core.Text.Abstractions;
using Scrivener.Core.Writing.Models;


namespace Scrivener.Core.Writing.Services;

/// <summary>
/// The only place that decides whether a write is allowed. It judges the finished set of file changes, not what a tool declares,
/// so a bug in a tool is not enough to violate the manuscript. The default answer is a refusal.
/// </summary>
public sealed partial class WritePolicy
{
    private readonly ServerOptions _options;
    private readonly ProjectAccess _access;
    private readonly IRtfDocumentReader _rtf;
    private readonly IFrontMatter _frontMatter;
    private readonly IWikiPaths _wikiPaths;

    public WritePolicy(ServerOptions options, ProjectAccess access, IRtfDocumentReader rtf, IFrontMatter frontMatter, IWikiPaths wikiPaths)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(access);
        ArgumentNullException.ThrowIfNull(rtf);
        ArgumentNullException.ThrowIfNull(frontMatter);
        ArgumentNullException.ThrowIfNull(wikiPaths);

        _options = options;
        _access = access;
        _rtf = rtf;
        _frontMatter = frontMatter;
        _wikiPaths = wikiPaths;
    }

    /// <summary>Part of a file name that identifies a conflict copy.</summary>
    public const string ConflictMark = ".conflict-";

    /// <summary>Preconditions of every write: writes enabled, a known format, a closed project in an allowed directory.</summary>
    public void DemandWritable(string projectDirectory)
    {
        if (!_options.AllowWrites)
        {
            throw Denied("writes are disabled (AllowWrites=false in the server configuration)");
        }

        _access.Authorize(projectDirectory);
        switch (_access.GetOpenState(projectDirectory))
        {
            case OpenState.Open:
                throw Denied("the project is open in Scrivener. Close it and try again");
            case OpenState.Locked:
                throw Denied("Files/user.lock exists, although Scrivener is not running here. If it is left over from a crash, open the project " +
                    "in Scrivener and close it normally. If the project is open on another computer, close it there");
        }

        if (!ProjectAccess.HasKnownFormat(projectDirectory))
        {
            throw Denied("unknown version of the project format (Files/version.txt)");
        }
    }

    /// <summary>Checks the whole set of changes. <paramref name="isServerPage"/> tells whether the operation may change the content of a document with this history.</summary>
    internal void Demand(
        WriteOperation operation,
        string documentId,
        string scrivxName,
        IReadOnlyList<FileChange> changes,
        ScrivxContent before,
        ScrivxContent after,
        Func<WriteOperation, string, bool> isServerPage)
    {
        foreach (var change in changes)
        {
            if (change.Path == scrivxName)
            {
                DemandBinder(operation, documentId, before, after);
            }
            else if (change.Path.StartsWith(WikiPaths.Prefix, StringComparison.Ordinal))
            {
                DemandArticle(operation, documentId, change, after);
            }
            else if (change.Path != DocsChecksum.Path)
            {
                DemandDocumentFile(operation, change, before, after, isServerPage);
            }
        }
    }

    /// <summary>Only exchange operations change articles, and the manuscript never goes to the wiki.</summary>
    private void DemandArticle(WriteOperation operation, string documentId, FileChange change, ScrivxContent after)
    {
        if (string.IsNullOrWhiteSpace(_options.WikiRoot))
        {
            throw Denied("WikiRoot is not configured");
        }

        _wikiPaths.Locate(_options.WikiRoot, change.Path[WikiPaths.Prefix.Length..]);
        if (change.After is null)
        {
            throw Denied("the server does not delete wiki articles");
        }

        if (after.Items.FirstOrDefault(i => i.Id == documentId) is not { IsInDraft: false, IsInTrash: false })
        {
            throw Denied("only documents outside the manuscript and the trash go to the wiki");
        }

        switch (operation)
        {
            case WriteOperation.ExportToWiki when change.Before is null:
            case WriteOperation.PushToWiki when change.Before is not null:
            case WriteOperation.SaveWikiConflict when change.Before is null && change.Path.Contains(ConflictMark, StringComparison.Ordinal):
            case WriteOperation.ImportFromWiki or WriteOperation.PullFromWiki or WriteOperation.UnlinkFromWiki
                when change.Before is not null && WithoutLink(change.Before) == WithoutLink(change.After):
                return;
            default:
                throw Denied($"the operation {operation} may not change the article {change.Path} this way");
        }

        string WithoutLink(byte[] article) => _frontMatter.RemoveLink(Encoding.UTF8.GetString(article).TrimStart('\uFEFF'));
    }

    private void DemandDocumentFile(
        WriteOperation operation, FileChange change, ScrivxContent before, ScrivxContent after, Func<WriteOperation, string, bool> isServerPage)
    {
        var match = DocumentFile().Match(change.Path);
        if (!match.Success)
        {
            throw Denied($"the server does not write the file {change.Path}");
        }

        var id = match.Groups["id"].Value;
        List<BinderItem> items = [.. before.Items.Concat(after.Items).Where(i => i.Id == id)];
        if (items.Count == 0)
        {
            throw Denied($"document {id} is not in the binder");
        }

        var isNew = !before.Items.Any(i => i.Id == id);
        var item = items[^1];
        switch (match.Groups["file"].Value)
        {
            // This rule comes first and does not depend on the operation or the settings.
            case "content.rtf" or "content.styles" when items.Exists(i => i.IsInDraft):
                throw Denied($"“{item.Title}” is in the manuscript, whose content the server never changes");

            // A document may stop using styles, but the server never deletes content.
            case "content.rtf" or "content.styles" when (change.After is not null || match.Groups["file"].Value == "content.styles")
                && TargetFolder(operation) is { } folder
                && items.TrueForAll(i => IsInside(i, folder)) && (isNew || IsUpdatable(operation, id, isServerPage)):
                return;

            case "content.rtf" or "content.styles":
                throw Denied($"the content of “{item.Title}” is not among the pages this operation may change");

            case "synopsis.txt" when operation == WriteOperation.SetSynopsis
                || (TargetFolder(operation) is { } folder && items.TrueForAll(i => IsInside(i, folder))):
                return;

            case "notes.rtf" when operation == WriteOperation.AppendNote && change.After is not null && KeepsNotes(change):
                return;

            case "notes.rtf" when operation == WriteOperation.AppendNote:
                throw Denied("notes may only be appended to, and this change would remove existing content");

            default:
                throw Denied($"the operation {operation} may not change the file {change.Path}");
        }
    }

    private void DemandBinder(WriteOperation operation, string documentId, ScrivxContent before, ScrivxContent after)
    {
        if (before.Identifier != after.Identifier)
        {
            throw Denied("the project identifier would change");
        }

        var duplicate = after.Items.GroupBy(i => i.Id, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw Denied($"the UUID {duplicate.Key} is duplicated in the binder");
        }

        DemandDefinitionsKept(before.Definitions, after.Definitions);
        var known = before.Items.Select(i => i.Id).ToHashSet();
        DemandSameLevel(before.Roots, after.Roots);

        void DemandSameLevel(IReadOnlyList<BinderItem> old, IReadOnlyList<BinderItem> current)
        {
            foreach (var added in current.Where(i => !known.Contains(i.Id)))
            {
                DemandNewItem(added);
            }

            List<BinderItem> kept = [.. current.Where(i => known.Contains(i.Id))];
            if (!kept.Select(i => i.Id).SequenceEqual(old.Select(i => i.Id)))
            {
                throw Denied("the server does not move or delete binder items");
            }

            foreach (var (o, c) in old.Zip(kept))
            {
                if ((o.Title, o.Type, o.IncludeInCompile) != (c.Title, c.Type, c.IncludeInCompile))
                {
                    throw Denied($"the server does not change the title, type or inclusion in compile (“{o.Title}”)");
                }

                var allowed = operation switch
                {
                    WriteOperation.SetMetadata => true,
                    WriteOperation.ExportToWiki or WriteOperation.UnlinkFromWiki when o.Id == documentId =>
                        SameMetadata(o, c, after.Definitions.CustomFields.Where(f => f.Title == ProjectDefinitions.WikiPathTitle).Select(f => f.Id)),
                    WriteOperation.PullFromWiki when o.Id == documentId => SameMetadata(o, c, [], ignoreKeywords: true),
                    _ => SameMetadata(o, c, []),
                };
                if (!allowed)
                {
                    throw Denied($"the operation {operation} may not change metadata (“{o.Title}”)");
                }

                DemandSameLevel(o.Children, c.Children);
            }
        }

        void DemandNewItem(BinderItem item)
        {
            var allowed = operation is WriteOperation.CreatePage or WriteOperation.ImportFromWiki
                && item.Type is BinderItemTypes.Text or BinderItemTypes.Folder
                && Guid.TryParseExact(item.Id, "D", out _)
                && IsInside(item, TargetFolder(operation)!)
                && item.Children.All(c => !known.Contains(c.Id));
            if (!allowed)
            {
                throw Denied($"new items may be created only in the folder “{TargetFolder(operation) ?? _options.InboxFolderTitle}” (“{item.Title}”)");
            }

            foreach (var child in item.Children)
            {
                DemandNewItem(child);
            }
        }
    }

    private static void DemandDefinitionsKept(ProjectDefinitions before, ProjectDefinitions after)
    {
        var kept = before.Labels.All(after.Labels.Contains)
            && before.Statuses.All(after.Statuses.Contains)
            && before.Keywords.All(after.Keywords.Contains)
            && before.CustomFields.All(f => after.CustomFields.Any(a =>
                (a.Id, a.Title, a.Type) == (f.Id, f.Title, f.Type) && f.Options.All(a.Options.Contains)));
        if (!kept)
        {
            throw Denied("the server does not delete or change existing labels, statuses, keywords and custom fields");
        }
    }

    private static bool SameMetadata(BinderItem a, BinderItem b, IEnumerable<string> ignoredFields, bool ignoreKeywords = false) =>
        (a.LabelId, a.StatusId) == (b.LabelId, b.StatusId)
        && (ignoreKeywords || a.KeywordIds.SequenceEqual(b.KeywordIds))
        && a.CustomMetadata.Keys.Union(b.CustomMetadata.Keys).Except(ignoredFields)
            .All(id => a.CustomMetadata.GetValueOrDefault(id) == b.CustomMetadata.GetValueOrDefault(id));

    private bool KeepsNotes(FileChange change) =>
        change.Before is null
        || _rtf.Read(change.After!).PlainText.StartsWith(_rtf.Read(change.Before).PlainText, StringComparison.Ordinal);

    private static bool IsUpdatable(WriteOperation operation, string id, Func<WriteOperation, string, bool> isServerPage) =>
        operation is WriteOperation.UpdatePage or WriteOperation.PullFromWiki && isServerPage(operation, id);

    private string? TargetFolder(WriteOperation operation) => operation switch
    {
        WriteOperation.CreatePage or WriteOperation.UpdatePage => _options.InboxFolderTitle,
        WriteOperation.ImportFromWiki or WriteOperation.PullFromWiki => _options.WikiFolderTitle,
        _ => null,
    };

    /// <summary>The server's folder is an ordinary top-level folder; Draft, Research and Trash have other types.</summary>
    private static bool IsInside(BinderItem item, string folderTitle) =>
        item.Root.Type == BinderItemTypes.Folder && item.Root.Title == folderTitle;

    private static ScrivenerException Denied(string reason) => new($"Write refused: {reason}.");

    [GeneratedRegex(@"^Files/Data/(?<id>[0-9A-Fa-f]{8}(-[0-9A-Fa-f]{4}){3}-[0-9A-Fa-f]{12})/(?<file>[a-z.]+)\z", RegexOptions.ExplicitCapture)]
    private static partial Regex DocumentFile();
}