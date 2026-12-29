using System.Security.Cryptography;
using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Common.Models;
using Scrivener.Core.Markdown.Abstractions;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Text.Abstractions;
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
public sealed class WikiSync
{
    private readonly ArticleEditor _editor;
    private readonly TimeProvider _clock;
    private readonly IMarkdownMerge _merge;
    private readonly ITextDiff _diff;
    private readonly IArticleDifferences _differences;
    private readonly WikiLinks _links;
    private readonly ArticleFromDocument _fromDocument;

    public WikiSync(
        ArticleEditor editor, TimeProvider clock, IMarkdownMerge merge, ITextDiff diff, IArticleDifferences differences, WikiLinks links,
        ArticleFromDocument fromDocument)
    {
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(merge);
        ArgumentNullException.ThrowIfNull(diff);
        ArgumentNullException.ThrowIfNull(differences);
        ArgumentNullException.ThrowIfNull(links);
        ArgumentNullException.ThrowIfNull(fromDocument);

        _editor = editor;
        _clock = clock;
        _merge = merge;
        _diff = diff;
        _differences = differences;
        _links = links;
        _fromDocument = fromDocument;
    }

    /// <summary>Updates a document from its article. <see cref="OtherSideChanges.Discard"/> discards the changes made in Scrivener.</summary>
    public SyncResult Pull(ScrivenerProject project, IWikiStore store, string document, OtherSideChanges changes)
    {
        var force = changes == OtherSideChanges.Discard;
        var (pair, view) = Verified(project, store, document);
        var (status, item, article, last) = pair;
        if (status is { State: LinkState.Synced, IsOutdated: false } && !force)
        {
            return Result(SyncOutcome.Unchanged, pair, "");
        }

        if (!force && status.State == LinkState.Conflict)
        {
            return Conflict(project, pair, view);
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
            return Result(SyncOutcome.Refreshed, pair, "");
        }

        return Result(SyncOutcome.Updated, pair, _diff.Render(last.Article, article.Unlinked)) with { ArticleTitle = article.Title == item.Title ? null : article.Title };
    }

    /// <summary>
    /// Updates every document whose article has changed or whose look can be refreshed. A refusal for one document does not stop the others,
    /// because the earlier ones are already written.
    /// </summary>
    public IReadOnlyList<PullAttempt> PullAll(ScrivenerProject project, IWikiStore store)
    {
        List<PullAttempt> attempts = [];
        foreach (var pair in _links.Status(project, store, null, null).Where(p => p.State is LinkState.Pull or LinkState.Conflict || p.IsOutdated))
        {
            try
            {
                attempts.Add(new PullAttempt(pair, Pull(project, store, pair.DocumentId!, OtherSideChanges.Protect), null));
            }
            catch (ScrivenerException e)
            {
                attempts.Add(new PullAttempt(pair, null, e.Message));
            }
        }

        return attempts;
    }

    /// <summary>
    /// Transfers changes from a document to its article. <see cref="PushStep.Preview"/> only shows what would change.
    /// <see cref="OtherSideChanges.Discard"/> discards the changes made in the wiki.
    /// </summary>
    public SyncResult Push(ScrivenerProject project, IWikiStore store, string document, PushStep step, OtherSideChanges changes)
    {
        var confirm = step == PushStep.Write;
        var force = changes == OtherSideChanges.Discard;
        var (pair, view) = Verified(project, store, document);
        var (status, item, article, _) = pair;
        if (status.State == LinkState.Synced)
        {
            return Result(SyncOutcome.Unchanged, pair, "");
        }

        if (!force && status.State == LinkState.Pull)
        {
            throw new ScrivenerException(
                $"Only the article {article.Path} has changed, and a push would discard those changes. Use {ToolNames.PullFromWiki} or, with the author's consent, force=true.");
        }

        if (!force && confirm && status.State == LinkState.Conflict)
        {
            return Conflict(project, pair, view);
        }

        var updated = _fromDocument.Build(
            project, pair, view, force || status.State == LinkState.Conflict ? OtherSideChanges.Discard : OtherSideChanges.Protect);
        var difference = _diff.Render(article.Unlinked, updated.Unlinked);
        if (!confirm)
        {
            return Result(SyncOutcome.Preview, pair, difference);
        }

        var linked = updated.WithLink(project.Identifier, item.Id, _clock.GetUtcNow());
        _editor.PushArticle(project, item, article.Path, article.Unlinked, updated.Unlinked, new ArticleFile(article.ToBytes(), linked.ToBytes()));
        return Result(SyncOutcome.Written, pair, difference);
    }

    /// <summary>Everything in which the two sides differ, numbered, for the author to choose from. Writes nothing.</summary>
    public ArticleComparison Compare(ScrivenerProject project, IWikiStore store, string document)
    {
        var (pair, view) = Verified(project, store, document);
        var (status, _, article, last) = pair;
        var mine = _fromDocument.Build(project, pair, view, OtherSideChanges.Protect);
        return new ArticleComparison(status, Version(article, mine), status.State == LinkState.Synced ? [] : _differences.Between(article, mine, last));
    }

    /// <summary>Writes one common version to both sides, from the numbers the author chose for each side.</summary>
    /// <param name="project">Project.</param>
    /// <param name="store">Wiki.</param>
    /// <param name="document">Linked document.</param>
    /// <param name="version"><see cref="ArticleComparison.Version"/> of the comparison the author has seen.</param>
    /// <param name="fromWiki">Numbers for which the author keeps the version from the wiki.</param>
    /// <param name="fromScrivener">Numbers for which the author keeps the version from Scrivener.</param>
    public SyncResult Resolve(
        ScrivenerProject project, IWikiStore store, string document, string? version, IReadOnlyCollection<int> fromWiki,
        IReadOnlyCollection<int> fromScrivener)
    {
        ArgumentNullException.ThrowIfNull(fromWiki);
        ArgumentNullException.ThrowIfNull(fromScrivener);

        if (string.IsNullOrWhiteSpace(version))
        {
            throw new ScrivenerException("Give the version of the list that the author has seen. Call without numbers to get the list.");
        }

        if (fromWiki.Intersect(fromScrivener).ToList() is { Count: > 0 } both)
        {
            throw new ScrivenerException($"Both sides were chosen for: {string.Join(", ", both)}.");
        }

        var choices = fromWiki.Distinct().ToDictionary(n => n, _ => ArticleSide.Wiki);
        foreach (var number in fromScrivener)
        {
            choices[number] = ArticleSide.Scrivener;
        }

        return Resolve(project, store, document, version.Trim(), choices);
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
        var (pair, view) = Verified(project, store, document);
        var (status, item, article, last) = pair;
        if (status.State == LinkState.Synced)
        {
            return Result(SyncOutcome.Unchanged, pair, "");
        }

        var mine = _fromDocument.Build(project, pair, view, OtherSideChanges.Protect);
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

        return Result(SyncOutcome.Resolved, pair, difference);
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
        article.Path, article.Body, view.Show(article.Body.ReplaceLineEndings("\n")), article.Summary, article.Tags, article.Unlinked,
        new ArticleFile(read.ToBytes(), article.WithLink(project.Identifier, item.Id, _clock.GetUtcNow()).ToBytes()), view.Image);

    private static string Version(WikiArticle article, WikiArticle mine) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{article.Unlinked}\0{mine.Unlinked}")))[..12];

    /// <summary>The pair of a document given by its UUID, title or path, and how its article looks in the document.</summary>
    private (LinkedPair Pair, ArticleView View) Verified(ScrivenerProject project, IWikiStore store, string document)
    {
        var linked = new LinkedArticles(project, store, _merge);
        var pair = _links.Verified(project, store, linked, document);
        return (pair, linked.View(pair.Article.Path, pair.Article.Body));
    }

    private SyncResult Conflict(ScrivenerProject project, LinkedPair pair, ArticleView view) => Result(
        SyncOutcome.Conflict, pair, _diff.Render(pair.Article.Unlinked, _fromDocument.Build(project, pair, view, OtherSideChanges.Protect).Unlinked));

    private static SyncResult Result(SyncOutcome outcome, LinkedPair pair, string difference) =>
        new(outcome, pair.Status.State, pair.Item.Path, pair.Article.Path, difference);
}
