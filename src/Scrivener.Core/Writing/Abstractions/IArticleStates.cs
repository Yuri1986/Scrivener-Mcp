using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Models;

namespace Scrivener.Core.Writing.Abstractions;

/// <summary>The state of a linked document, as the journal keeps it after an exchange with the wiki.</summary>
public interface IArticleStates
{
    /// <summary>The current state of the document, together with the given state of the article.</summary>
    WikiState Current(ScrivenerProject project, BinderItem item, string wikiPath, string article);

    /// <summary>The state a document has after the article is written to it.</summary>
    WikiState From(ScrivenerProject project, string title, ArticleContent article);
}