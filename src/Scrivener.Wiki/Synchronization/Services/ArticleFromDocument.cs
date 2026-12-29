using Scrivener.Core.Markdown.Abstractions;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Services;
using Scrivener.Wiki.Exchange.Services;
using Scrivener.Wiki.Storage.Models;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Wiki.Synchronization.Services;

/// <summary>Makes the article a linked document stands for.</summary>
public sealed class ArticleFromDocument
{
    private readonly IMarkdownMerge _merge;
    private readonly IProjectNames _names;

    public ArticleFromDocument(IMarkdownMerge merge, IProjectNames names)
    {
        ArgumentNullException.ThrowIfNull(merge);
        ArgumentNullException.ThrowIfNull(names);

        _merge = merge;
        _names = names;
    }

    /// <summary>The article with the content and fields of the document. Unchanged paragraphs and fields keep their form from the wiki.</summary>
    /// <param name="project">Project.</param>
    /// <param name="pair">The document and its article.</param>
    /// <param name="view">How the article looks in the document.</param>
    /// <param name="changes"><see cref="OtherSideChanges.Discard"/> takes the title of the document also when it did not change since the last exchange.</param>
    public WikiArticle Build(ScrivenerProject project, LinkedPair pair, ArticleView view, OtherSideChanges changes)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(pair);
        ArgumentNullException.ThrowIfNull(view);

        var (_, item, article, last) = pair;
        var body = _merge.Apply(article.Body, project.ReadContent(item), project.ReadComments(item), project.Styles, view);
        body = view.RestoreMovedImages(body);
        // The title could differ already after a pull, because the server does not change titles in the binder. That is not the author's change.
        var renamed = item.Title != article.Title && (changes == OtherSideChanges.Discard || (last.Title is not null && last.Title != item.Title));
        var synopsis = project.ReadSynopsis(item);
        var keywords = project.Definitions.KeywordsOf(item);
        return article.With(
            body,
            renamed ? item.Title : null,
            synopsis == article.Summary.ReplaceLineEndings("\n").Trim() ? null : synopsis,
            _names.SameSet(keywords, article.Tags) ? null : keywords);
    }
}
