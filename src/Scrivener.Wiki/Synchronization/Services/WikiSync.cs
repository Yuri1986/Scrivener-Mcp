using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Common.Models;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Text.Abstractions;
using Scrivener.Core.Writing.Abstractions;
using Scrivener.Core.Writing.Models;
using Scrivener.Core.Writing.Services;
using Scrivener.Wiki.Exchange.Services;
using Scrivener.Wiki.Storage.Abstractions;
using Scrivener.Wiki.Storage.Models;
using Scrivener.Wiki.Synchronization.Abstractions;
using Scrivener.Wiki.Synchronization.Models;


namespace Scrivener.Wiki.Synchronization.Services;

/// <summary>
/// Updates linked pairs. The wiki is the source of truth, so a pull is routine, and a push requires confirmation.
/// When both sides have changed, nothing is overwritten without <c>force</c>.
/// </summary>
public sealed partial class WikiSync
{
    private readonly ArticleEditor _editor;
    private readonly TimeProvider _clock;
    private readonly IMarkdownMerge _merge;
    private readonly ITextDiff _diff;
    private readonly IWikiPaths _paths;
    private readonly IPolishMarkers _markers;
    private readonly IArticleStates _states;
    private readonly IArticleDifferences _differences;

    public WikiSync(ArticleEditor editor, TimeProvider clock, IMarkdownMerge merge, ITextDiff diff, IWikiPaths paths, IPolishMarkers markers, IArticleStates states, IArticleDifferences differences)
    {
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(merge);
        ArgumentNullException.ThrowIfNull(diff);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(markers);
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(differences);

        _editor = editor;
        _clock = clock;
        _merge = merge;
        _diff = diff;
        _paths = paths;
        _markers = markers;
        _states = states;
        _differences = differences;
    }

    private sealed record Pair(LinkStatus Status, BinderItem Item, WikiArticle Article, WikiState Last, ArticleView View);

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

            if (article.Link is { } link && Same(link.Project, project.Identifier)
                && !items.Exists(i => Same(i.Id, link.DocumentId) && Same(project.Definitions.WikiPath(i)!, path)))
            {
                result.Add(new LinkStatus(LinkState.Broken, null, "?", path, $"the article points to document {link.DocumentId}, which is not linked to it"));
            }
        }

        if (string.IsNullOrWhiteSpace(wikiPath))
        {
            return result;
        }

        var wanted = _paths.Normalize(wikiPath);
        var matching = result.FindAll(s => Same(s.WikiPath, wanted));
        return matching.Count > 0 ? matching : throw new ScrivenerException($"The article {wanted} is not linked to this project.");
    }

    /// <summary>State of documents with the <c>WikiPath</c> field, without looking for orphaned articles in the whole wiki.</summary>
    public List<LinkStatus> LinkedDocuments(ScrivenerProject project, IWikiStore store)
    {
        var linked = new LinkedArticles(project, store, _merge);
        return [.. project.ItemsWithTrash().Where(i => project.Definitions.WikiPath(i) is not null).Select(i => Check(project, store, linked, i).Status)];
    }

    /// <summary>Updates a document from its article. <see cref="OtherSideChanges.Discard"/> discards the changes made in Scrivener.</summary>
    public SyncResult Pull(ScrivenerProject project, IWikiStore store, string document, OtherSideChanges changes)
    {
        var force = changes == OtherSideChanges.Discard;
        var item = Linked(project, document);
        var (status, _, article, last, view) = Verified(project, store, item);
        if (status is { State: LinkState.Synced, IsOutdated: false } && !force)
        {
            return new SyncResult("no change: both sides match", item.Path, article.Path, "");
        }

        if (!force && status.State == LinkState.Conflict)
        {
            return Conflict(project, item, article, last, view);
        }

        if (!force && status.State == LinkState.Push)
        {
            throw new ScrivenerException(
                $"Only the document “{item.Title}” has changed, and a pull would discard those changes. Use {ToolNames.PushToWiki} or, with the author's consent, force=true.");
        }

        DemandNoOwnImages(project, item, last, view);
        _editor.PullArticle(project, item, Content(project, item, article, article, view));
        if (status.State == LinkState.Synced)
        {
            return new SyncResult("refreshed the look of the document; the content did not change", item.Path, article.Path, "");
        }

        var title = article.Title == item.Title ? "" : $" The article title is “{article.Title}”; the server does not change titles in the binder.";
        return new SyncResult("updated the document." + title, item.Path, article.Path, _diff.Render(last.Article, article.Unlinked));
    }

    /// <summary>
    /// Transfers changes from a document to its article. <see cref="PushStep.Preview"/> only shows what would change.
    /// <see cref="OtherSideChanges.Discard"/> discards the changes made in the wiki.
    /// </summary>
    public SyncResult Push(ScrivenerProject project, IWikiStore store, string document, PushStep step, OtherSideChanges changes)
    {
        var confirm = step == PushStep.Write;
        var force = changes == OtherSideChanges.Discard;
        var item = Linked(project, document);
        var (status, _, article, last, view) = Verified(project, store, item);
        if (status.State == LinkState.Synced)
        {
            return new SyncResult("no change: both sides match", item.Path, article.Path, "");
        }

        if (!force && status.State == LinkState.Pull)
        {
            throw new ScrivenerException(
                $"Only the article {article.Path} has changed, and a push would discard those changes. Use {ToolNames.PullFromWiki} or, with the author's consent, force=true.");
        }

        if (!force && confirm && status.State == LinkState.Conflict)
        {
            return Conflict(project, item, article, last, view);
        }

        var updated = FromDocument(project, item, article, last, view, force || status.State == LinkState.Conflict);
        var difference = _diff.Render(article.Unlinked, updated.Unlinked);
        if (!confirm)
        {
            return new SyncResult(
                (status.State == LinkState.Conflict ? "CONFLICT: both sides have changed. " : "") +
                "Preview, nothing was written. Show it to the author and, once they agree, call again with confirm=true" +
                (status.State is LinkState.Push ? "." : " and force=true to discard the changes from the wiki."),
                item.Path, article.Path, difference);
        }

        var linked = updated.WithLink(project.Identifier, item.Id, _clock.GetUtcNow());
        _editor.PushArticle(project, item, article.Path, article.Unlinked, updated.Unlinked, new ArticleFile(article.ToBytes(), linked.ToBytes()));
        return new SyncResult("written to the wiki", item.Path, article.Path, difference);
    }

    /// <summary>Everything in which the two sides differ, numbered, for the author to choose from. Writes nothing.</summary>
    public ArticleComparison Compare(ScrivenerProject project, IWikiStore store, string document)
    {
        var item = Linked(project, document);
        var (status, _, article, last, view) = Verified(project, store, item);
        var mine = FromDocument(project, item, article, last, view, force: false);
        return new ArticleComparison(status, Version(article, mine), status.State == LinkState.Synced ? [] : _differences.Between(article, mine, last));
    }

    /// <summary>Writes one common version to both sides. <paramref name="choices"/> says for each difference which side the author keeps.</summary>
    /// <param name="project">Project.</param>
    /// <param name="store">Wiki.</param>
    /// <param name="document">Linked document.</param>
    /// <param name="version"><see cref="ArticleComparison.Version"/> of the comparison the author has seen.</param>
    /// <param name="choices">A side for every number of that comparison.</param>
    public SyncResult Resolve(
        ScrivenerProject project, IWikiStore store, string document, string version, IReadOnlyDictionary<int, ArticleSide> choices)
    {
        var item = Linked(project, document);
        var (status, _, article, last, view) = Verified(project, store, item);
        if (status.State == LinkState.Synced)
        {
            return new SyncResult("no change: both sides match", item.Path, article.Path, "");
        }

        var mine = FromDocument(project, item, article, last, view, force: false);
        if (version != Version(article, mine))
        {
            throw new ScrivenerException("The article or the document has changed since that list. Show the author the current differences and ask again.");
        }

        var numbers = _differences.Between(article, mine, last).Select(d => d.Number).ToList();
        if (numbers.Except(choices.Keys).ToList() is { Count: > 0 } missing)
        {
            throw new ScrivenerException($"No side was chosen for: {string.Join(", ", missing)}. Ask the author about every difference.");
        }

        if (choices.Keys.Except(numbers).ToList() is { Count: > 0 } unknown)
        {
            throw new ScrivenerException($"There is no difference with the number: {string.Join(", ", unknown)}.");
        }

        var merged = _differences.Merge(article, mine, last, choices);
        var difference = _diff.Render(article.Unlinked, merged.Unlinked);
        if (merged.Unlinked == mine.Unlinked)
        {
            // The document already has this version, so it does not need to be written.
            _editor.PushArticle(
                project, item, article.Path, article.Unlinked, merged.Unlinked,
                new ArticleFile(article.ToBytes(), merged.WithLink(project.Identifier, item.Id, _clock.GetUtcNow()).ToBytes()));
        }
        else
        {
            DemandNoOwnImages(project, item, last, view);
            var shown = new LinkedArticles(project, store, _merge).View(article.Path, merged.Body);
            _editor.ResolveArticle(project, item, Content(project, item, article, merged, shown));
        }

        return new SyncResult("written; both sides now have the same version", item.Path, article.Path, difference);
    }

    /// <summary>The document shows an image with a missing file literally, so that also takes a place from the article.</summary>
    private static void DemandNoOwnImages(ScrivenerProject project, BinderItem item, WikiState last, ArticleView view)
    {
        var content = project.ReadContent(item);
        if (content.ImageCount > 0 && content.ImageCount + view.CountImages(content.PlainText) > view.CountImages(last.Article))
        {
            throw new ScrivenerException($"Document “{item.Title}” has an image inserted in Scrivener, and replacing the content would remove it.");
        }
    }

    /// <summary>The content for a document: <paramref name="article"/> is what both sides are to have, <paramref name="read"/> is the article as it is in the wiki.</summary>
    private ArticleContent Content(ScrivenerProject project, BinderItem item, WikiArticle read, WikiArticle article, ArticleView view) => new(
        article.Path, article.Body, view.Show(Lines(article.Body)), article.Summary, article.Tags, article.Unlinked,
        new ArticleFile(read.ToBytes(), article.WithLink(project.Identifier, item.Id, _clock.GetUtcNow()).ToBytes()), view.Image);

    private static string Version(WikiArticle article, WikiArticle mine) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{article.Unlinked}\0{mine.Unlinked}")))[..12];

    private static BinderItem Linked(ScrivenerProject project, string document)
    {
        var item = project.Find(document);
        return project.Definitions.WikiPath(item) is not null
            ? item
            : throw new ScrivenerException($"“{item.Title}” is not linked to a wiki article.");
    }

    private Pair Verified(ScrivenerProject project, IWikiStore store, BinderItem item)
    {
        var (status, pair) = Check(project, store, new LinkedArticles(project, store, _merge), item);
        return pair ?? throw new ScrivenerException($"Broken link “{item.Path}” ↔ {status.WikiPath}: {status.Detail}.");
    }

    private (LinkStatus Status, Pair? Pair) Check(ScrivenerProject project, IWikiStore store, LinkedArticles linked, BinderItem item)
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

        if (article.Link is not { } link || !Same(link.DocumentId, item.Id) || !Same(link.Project, project.Identifier))
        {
            return Broken("the article does not point to this document");
        }

        var view = linked.View(path, article.Body);
        var shown = view.Show(Lines(article.Body));
        var last = _editor.LastExchange(project, item);
        if (last is null || !Same(last.Path, path))
        {
            // The project may have been moved to another folder. The hash in the article proves that the state is from its last exchange.
            last = _editor.Exchanges(project, item).FirstOrDefault(s => Same(s.Path, path) && article.WasSyncedAs(s.Article));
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
        Add(!SameNames(now.Keywords, last.Keywords), "keywords");
        Add(last.Title is not null && now.Title != last.Title, "title");
        var state = (article.Unlinked != last.Article, changes.Count > 0) switch
        {
            (false, false) => LinkState.Synced,
            (true, false) => LinkState.Pull,
            (false, true) => LinkState.Push,
            _ => LinkState.Conflict,
        };
        var outdated = state == LinkState.Synced && _editor.IsOutdated(project, item, shown);
        var status = new LinkStatus(
            state, item.Id, item.Path, article.Path,
            outdated ? $"{ToolNames.PullFromWiki} will improve the look, e.g. links" : changes.Count > 0 ? "changed in Scrivener: " + string.Join(", ", changes) : "")
        { IsOutdated = outdated };
        return (status, new Pair(status, item, article, last, view));

        // The same link may be literal in one state and internal in the other.
        string Comparable(string text) => BlankLines().Replace(_merge.Render(view.Show(_markers.ToEnglish(text)), project.Styles).ToMarkdown(), "\n");

        (LinkStatus, Pair?) Broken(string detail) => (new LinkStatus(LinkState.Broken, item.Id, item.Path, path, detail), null);

        void Add(bool changed, string name)
        {
            if (changed)
            {
                changes.Add(name);
            }
        }
    }

    /// <summary>The article with the content and fields of the document. Unchanged paragraphs and fields keep their form from the wiki.</summary>
    private WikiArticle FromDocument(ScrivenerProject project, BinderItem item, WikiArticle article, WikiState last, ArticleView view, bool force)
    {
        var body = _merge.Apply(article.Body, project.ReadContent(item), project.ReadComments(item), project.Styles, view);
        body = view.RestoreMovedImages(body);
        // The title could differ already after a pull, because the server does not change titles in the binder. That is not the author's change.
        var renamed = item.Title != article.Title && (force || (last.Title is not null && last.Title != item.Title));
        var synopsis = project.ReadSynopsis(item);
        var keywords = project.Definitions.KeywordsOf(item);
        return article.With(
            body,
            renamed ? item.Title : null,
            synopsis == article.Summary.ReplaceLineEndings("\n").Trim() ? null : synopsis,
            SameNames(keywords, article.Tags) ? null : keywords);
    }

    private SyncResult Conflict(ScrivenerProject project, BinderItem item, WikiArticle article, WikiState last, ArticleView view)
    {
        var mine = FromDocument(project, item, article, last, view, force: false);
        return new SyncResult(
            "CONFLICT: both sides have changed, so nothing was overwritten. Neither side is right by default. " +
            $"List the differences with {ToolNames.ResolveDifferences} and ask the author which side to keep for each.",
            item.Path, article.Path, _diff.Render(article.Unlinked, mine.Unlinked));
    }

    private static string Lines(string text) => text.ReplaceLineEndings("\n");

    private static bool SameNames(IEnumerable<string> a, IEnumerable<string> b) => a.ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(b);

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@"\n{2,}")]
    private static partial Regex BlankLines();
}