using System.Text.RegularExpressions;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Common.Models;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.Markdown.Abstractions;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Rtf.Models;
using Scrivener.Core.Text.Abstractions;
using Scrivener.Core.Writing.Abstractions;
using Scrivener.Core.Writing.Models;
using Scrivener.Core.Writing.Services;
using Scrivener.Wiki.Exchange.Services;
using Scrivener.Wiki.Storage.Abstractions;
using Scrivener.Wiki.Storage.Models;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Wiki.Synchronization.Services;

/// <summary>Finds out the state of the links between documents and articles: which side has changed since their last exchange.</summary>
public sealed partial class WikiLinks
{
    private readonly ServerOptions _options;
    private readonly ChangeHistory _history;
    private readonly IMarkdownMerge _merge;
    private readonly IWikiPaths _paths;
    private readonly IPolishMarkers _markers;
    private readonly IArticleStates _states;
    private readonly IProjectNames _names;

    public WikiLinks(
        ServerOptions options, ChangeHistory history, IMarkdownMerge merge, IWikiPaths paths, IPolishMarkers markers, IArticleStates states,
        IProjectNames names)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(merge);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(markers);
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(names);

        _options = options;
        _history = history;
        _merge = merge;
        _paths = paths;
        _markers = markers;
        _states = states;
        _names = names;
    }

    /// <summary>State of all pairs, or of one given by its document or article path.</summary>
    public IReadOnlyList<LinkStatus> Status(ScrivenerProject project, IWikiStore store, string? document, string? wikiPath)
    {
        if (!string.IsNullOrWhiteSpace(document))
        {
            return [Check(project, store, new LinkedArticles(project, store, _merge), Linked(project, document)).Status];
        }

        var items = project.ItemsWithTrash().Where(i => project.Definitions.WikiPath(i) is not null).ToList();
        var result = LinkedDocuments(project, store);
        foreach (var path in store.List())
        {
            WikiArticle article;
            try
            {
                article = store.Read(path);
            }
            catch (ScrivenerException)
            {
                // wiki_list reports unreadable articles; only links matter here.
                continue;
            }

            if (article.Link is { } link && link.IsOfProject(project.Identifier)
                && !items.Exists(i => link.PointsTo(project.Identifier, i.Id) && _paths.Same(project.Definitions.WikiPath(i)!, path)))
            {
                result.Add(new LinkStatus(LinkState.Broken, null, "?", path, $"the article points to document {link.DocumentId}, which is not linked to it"));
            }
        }

        if (string.IsNullOrWhiteSpace(wikiPath))
        {
            return result;
        }

        var wanted = _paths.Normalize(wikiPath);
        var matching = result.FindAll(s => _paths.Same(s.WikiPath, wanted));
        return matching.Count > 0 ? matching : throw new ScrivenerException($"The article {wanted} is not linked to this project.");
    }

    /// <summary>State of documents with the <c>WikiPath</c> field, without looking for orphaned articles in the whole wiki.</summary>
    public List<LinkStatus> LinkedDocuments(ScrivenerProject project, IWikiStore store)
    {
        var linked = new LinkedArticles(project, store, _merge);
        return [.. project.ItemsWithTrash().Where(i => project.Definitions.WikiPath(i) is not null).Select(i => Check(project, store, linked, i).Status)];
    }

    /// <summary>The document with the given UUID, title or path. One that is not linked to an article is refused.</summary>
    private static BinderItem Linked(ScrivenerProject project, string document)
    {
        var item = project.Find(document);
        return project.Definitions.WikiPath(item) is not null
            ? item
            : throw new ScrivenerException($"“{item.Title}” is not linked to a wiki article.");
    }

    /// <summary>The pair of a document given by its UUID, title or path. A document without a link and a broken link are refused with the reason.</summary>
    public LinkedPair Verified(ScrivenerProject project, IWikiStore store, LinkedArticles linked, string document)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(linked);

        var item = Linked(project, document);
        var (status, pair) = Check(project, store, linked, item);
        return pair ?? throw new ScrivenerException($"Broken link “{item.Path}” ↔ {status.WikiPath}: {status.Detail}.");
    }

    private (LinkStatus Status, LinkedPair? Pair) Check(ScrivenerProject project, IWikiStore store, LinkedArticles linked, BinderItem item)
    {
        var path = project.Definitions.WikiPath(item)!;
        if (item.IsInTrash || item.IsInDraft)
        {
            return Broken(item.IsInTrash ? "the document is in the trash" : "the document is in the manuscript, and prose is not exchanged with the wiki");
        }

        WikiArticle article;
        try
        {
            if (!store.Exists(path))
            {
                return Broken("there is no such article; it may have been moved or deleted");
            }

            article = store.Read(path);
        }
        catch (ScrivenerException e)
        {
            return Broken(e.Message.TrimEnd('.'));
        }

        if (article.FrontMatterError is not null)
        {
            return Broken("the front matter of the article is unreadable");
        }

        if (article.Link is not { } link || !link.PointsTo(project.Identifier, item.Id))
        {
            return Broken("the article does not point to this document");
        }

        var view = linked.View(path, article.Body);
        var shown = view.Show(article.Body.ReplaceLineEndings("\n"));
        var last = _history.LastExchange(project, item.Id);
        if (last is null || !_paths.Same(last.Path, path))
        {
            // The project may have been moved to another folder. The hash in the article proves that the state is from its last exchange.
            last = _history.Exchanges(project, item.Id).FirstOrDefault(s => _paths.Same(s.Path, path) && article.WasSyncedAs(s.Article));
        }

        if (last is null)
        {
            // Without the journal, all that is known is whether the article has changed. If not, it is the reference state.
            if (link.SyncHash != article.SyncHash)
            {
                return Broken("the journal does not know the last exchange, and the article has changed since then. Remove the link and import the article again");
            }

            last = _states.From(project, article.Title, new ArticleContent(
                path, article.Body, shown, article.Summary, article.Tags, article.Unlinked, new ArticleFile(article.ToBytes(), article.ToBytes())));
        }

        var now = _states.Current(project, item, path, article.Unlinked);
        List<string> changes = [];
        Add(now.Body != last.Body && Comparable(now.Body) != Comparable(last.Body), "content");
        Add(now.Synopsis != last.Synopsis, "synopsis");
        Add(!_names.SameSet(now.Keywords, last.Keywords), "keywords");
        Add(last.Title is not null && now.Title != last.Title, "title");
        var state = (article.Unlinked != last.Article, changes.Count > 0) switch
        {
            (false, false) => LinkState.Synced,
            (true, false) => LinkState.Pull,
            (false, true) => LinkState.Push,
            _ => LinkState.Conflict,
        };
        var outdated = state == LinkState.Synced && IsOutdated(project, item, shown);
        var status = new LinkStatus(
            state, item.Id, item.Path, article.Path,
            outdated ? $"{ToolNames.PullFromWiki} will improve the look, e.g. links" : changes.Count > 0 ? "changed in Scrivener: " + string.Join(", ", changes) : "")
        { IsOutdated = outdated };
        return (status, new LinkedPair(status, item, article, last));

        // The same link may be literal in one state and internal in the other.
        string Comparable(string text) => BlankLines().Replace(_merge.Render(view.Show(_markers.ToEnglish(text)), project.Styles).ToMarkdown(), "\n");

        (LinkStatus, LinkedPair?) Broken(string detail) => (new LinkStatus(LinkState.Broken, item.Id, item.Path, path, detail), null);

        void Add(bool changed, string name)
        {
            if (changed)
            {
                changes.Add(name);
            }
        }
    }

    /// <summary>Whether writing the article again would improve the look of the document, e.g. because new link targets have appeared.</summary>
    private bool IsOutdated(ScrivenerProject project, BinderItem item, string shown)
    {
        // There is no point in offering a pull that would be refused anyway.
        return item.IsInFolder(_options.WikiFolderTitle) && project.ReadComments(item).Count == 0
            && project.ReadContent(item) is var now && _merge.Render(shown.ReplaceLineEndings("\n").Trim('\n'), project.Styles) is var better
            // Fewer images mean that their files are gone from the wiki, and a refresh would remove them from the document too.
            && better.ImageCount >= now.ImageCount && Look(now) != Look(better);

        (string, int) Look(RtfDocument document) => (_markers.ToEnglish(document.ToMarkdown()), document.Paragraphs.Count(p => p.Text.Length > 0 && (p.IsCode || p.IsRow || p.Runs.Any(r => r.Style.Code || r.Style.Strikethrough || r.Style.Highlight))));
    }

    [GeneratedRegex(@"\n{2,}")]
    private static partial Regex BlankLines();
}
