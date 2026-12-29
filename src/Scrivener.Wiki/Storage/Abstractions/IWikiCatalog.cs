using Scrivener.Core.Project.Services;

namespace Scrivener.Wiki.Storage.Abstractions;

/// <summary>What a reader sees of the wiki: the list of articles, one article, and the lines with a text.</summary>
public interface IWikiCatalog
{
    /// <summary>The articles of a folder with their title, tags, summary and link. An unreadable file is listed with its error.</summary>
    /// <param name="store">Wiki.</param>
    /// <param name="folder">Folder in the wiki; nothing = the whole wiki.</param>
    /// <param name="tag">Only articles with this tag; <c>a</c> also covers <c>a/b</c>.</param>
    /// <param name="project">The open project, to say where a link leads; <c>null</c> when none is open.</param>
    string List(IWikiStore store, string? folder, string? tag, ScrivenerProject? project);

    /// <summary>An article verbatim, preceded by its links to other articles and to the project.</summary>
    string Read(IWikiStore store, string path, ScrivenerProject? project);

    /// <summary>The lines with a literal text, including front matter and paths.</summary>
    string Search(IWikiStore store, string query, string? folder, StringComparison comparison);
}
