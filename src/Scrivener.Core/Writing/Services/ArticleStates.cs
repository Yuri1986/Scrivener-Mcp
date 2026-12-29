using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Abstractions;
using Scrivener.Core.Writing.Models;

namespace Scrivener.Core.Writing.Services;

public sealed class ArticleStates : IArticleStates
{
    private readonly IPageWriter _pages;
    private readonly IEditText _text;
    private readonly IProjectNames _names;

    public ArticleStates(IPageWriter pages, IEditText text, IProjectNames names)
    {
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(names);

        _names = names;
        _pages = pages;
        _text = text;
    }

    public WikiState Current(ScrivenerProject project, BinderItem item, string wikiPath, string article) => new(
        wikiPath, article, project.ReadContent(item).ToMarkdown(project.ReadComments(item)), project.ReadSynopsis(item),
        project.Definitions.KeywordsOf(item), item.Title);

    public WikiState From(ScrivenerProject project, string title, ArticleContent article)
    {
        var known = project.Definitions.Keywords;
        return new WikiState(
            article.WikiPath, article.Base, _pages.Rendered(project, _text.Lines(article.Shown).Trim('\n')), _text.Lines(article.Summary).Trim(),
            article.Tags.Count == 0 ? [] : [.. _text.Names(article.Tags).Select(n => _names.Find(known, n)?.Title ?? n)], title);
    }
}