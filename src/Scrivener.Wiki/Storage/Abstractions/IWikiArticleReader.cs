using Scrivener.Wiki.Storage.Models;

namespace Scrivener.Wiki.Storage.Abstractions;

public interface IWikiArticleReader
{
    /// <summary>Reads an article from the content of its file. Front matter that cannot be read is reported in the article, not thrown.</summary>
    /// <param name="path">Path relative to the wiki directory, with <c>/</c>.</param>
    /// <param name="content"></param>
    WikiArticle Parse(string path, byte[] content);
}