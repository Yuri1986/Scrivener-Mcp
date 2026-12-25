using Scrivener.Wiki.Dialects.Abstractions;
using Scrivener.Wiki.Storage.Models;

namespace Scrivener.Wiki.Storage.Abstractions;

/// <summary>Reads articles. Writing goes through <see cref="Core.Writing.Services.ProjectWriter"/>, together with the change of the project. Paths are relative, with <c>/</c> and the <c>.md</c> extension.</summary>
public interface IWikiStore
{
    IWikiDialect Dialect { get; }

    /// <summary>Paths of all articles, sorted.</summary>
    IReadOnlyList<string> List();

    /// <summary>Paths of PNG and JPEG images.</summary>
    IReadOnlyList<string> Images();

    /// <summary>Content of an image; <c>null</c> when the file cannot be read or is larger than <paramref name="maxBytes"/>.</summary>
    byte[]? ReadImage(string path, long maxBytes);

    bool Exists(string path);

    WikiArticle Read(string path);
}