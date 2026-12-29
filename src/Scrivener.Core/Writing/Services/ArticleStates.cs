using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Models;

namespace Scrivener.Core.Writing.Services;

/// <summary>The state of a linked document, as the journal keeps it after an exchange with the wiki.</summary>
public sealed class ArticleStates
{
    private readonly PageWriter _pages;
    private readonly EditText _text;
    private readonly ProjectNames _names;

    public ArticleStates(PageWriter pages, EditText text, ProjectNames names)
    {
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(names);

        _pages = pages;
        _text = text;
        _names = names;
    }

    /// <summary>The current state of the document, together with the given state of the article.</summary>
    public WikiState Current(ScrivenerProject project, BinderItem item, string wikiPath, string article) => new(
        wikiPath, article, project.ReadContent(item).ToMarkdown(project.ReadComments(item)), project.ReadSynopsis(item),
        project.Definitions.KeywordsOf(item), item.Title);

    /// <summary>The state a document has after the article is written to it.</summary>
    public WikiState From(ScrivenerProject project, string title, ArticleContent article)
    {
        var known = project.Definitions.Keywords;
        return new WikiState(
            article.WikiPath, article.Base, _pages.Rendered(project, _text.Lines(article.Shown).Trim('\n')), _text.Lines(article.Summary).Trim(),
            article.Tags.Count == 0 ? [] : [.. _text.Names(article.Tags).Select(n => _names.Find(known, n)?.Title ?? n)], title);
    }
}