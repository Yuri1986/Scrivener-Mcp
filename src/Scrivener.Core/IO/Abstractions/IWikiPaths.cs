namespace Scrivener.Core.IO.Abstractions;

/// <summary>The grammar of article paths: relative to the wiki directory, with <c>/</c>.</summary>
public interface IWikiPaths
{
    /// <summary>The path with <c>/</c> and the extension. A path that could leave the wiki directory is refused.</summary>
    string Normalize(string path);

    /// <summary>Whether two normalized paths name the same article. Case does not count, as on the disk the wiki lies on.</summary>
    bool Same(string a, string b);

    /// <summary>Whether the path has the extension of an article.</summary>
    bool IsArticle(string path);

    bool IsImage(string path);

    /// <summary>The normalized path of a file to create. A name Windows does not allow is refused.</summary>
    string ForNewFile(string path);

    /// <summary>A file name made from a title.</summary>
    string FileName(string title);

    /// <summary>The full path of an article. A path that lies outside the wiki directory is refused.</summary>
    string Locate(string root, string relative);

    /// <summary>The full path of an image. A path that lies outside the wiki directory or is not an image is refused.</summary>
    string LocateImage(string root, string relative);
}