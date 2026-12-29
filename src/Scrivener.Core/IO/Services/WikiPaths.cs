using System.Text.RegularExpressions;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.IO.Abstractions;

namespace Scrivener.Core.IO.Services;

/// <summary>The only way from a path to a wiki file: <c>.md</c> articles and, read-only, images inside the wiki directory.</summary>
public sealed partial class WikiPaths
{
    private readonly IPathGuard _guard;

    public WikiPaths(IPathGuard guard)
    {
        ArgumentNullException.ThrowIfNull(guard);

        _guard = guard;
    }

    public const string Extension = ".md";

    private static readonly string[] ImageExtensions = [".png", ".jpg", ".jpeg"];

    /// <summary>Start of a wiki file path in a change set. All other paths are relative to the project folder.</summary>
    public const string Prefix = "wiki:";

    /// <summary>Relative path with <c>/</c> separators and the <c>.md</c> extension.</summary>
    public string Normalize(string path)
    {
        var relative = path.Trim().Replace('\\', '/');
        if (!IsArticle(relative))
        {
            relative += Extension;
        }

        return Checked(relative, path);
    }

    /// <summary>Whether two normalized paths name the same article. Case does not count, as on the disk the wiki lies on.</summary>
    public bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether the path has the extension of an article.</summary>
    public bool IsArticle(string path) => path.EndsWith(Extension, StringComparison.OrdinalIgnoreCase);

    public bool IsImage(string path) => ImageExtensions.Any(e => path.EndsWith(e, StringComparison.OrdinalIgnoreCase));

    private static string Checked(string relative, string path)
    {
        // Names starting with a dot belong to the wiki tool. On Windows a colon means a drive or an alternate data stream.
        return relative.Split('/').Any(s => s.Trim().Length == 0 || s.StartsWith('.') || s.AsSpan().ContainsAny(':', '\0'))
            ? throw new ScrivenerException($"Article path not allowed: “{path}”. Give a path relative to the wiki directory, e.g. Characters/Ala.md.")
            : relative;
    }

    /// <summary>Checks the names of a new file: they must work on Windows, whatever system the server runs on.</summary>
    public string ForNewFile(string path)
    {
        var relative = Normalize(path);
        return relative.Split('/').Any(s => ForbiddenCharacters().IsMatch(s) || s != s.Trim() || s.EndsWith('.') || ReservedName().IsMatch(s))
            ? throw new ScrivenerException($"Windows does not allow this file or folder name: “{path}”.")
            : relative;
    }

    /// <summary>File name made from a title; a hyphen replaces forbidden characters.</summary>
    public string FileName(string title)
    {
        var name = ForbiddenCharacters().Replace(title, "-").Trim().TrimStart('.').TrimEnd('.', ' ');
        return (name.Length == 0 || ReservedName().IsMatch(name) ? "_" + name : name) + Extension;
    }

    /// <summary>Full path of a file. Rejects everything that lies outside <paramref name="root"/> after resolving links.</summary>
    public string Locate(string root, string relative) => Resolve(root, Normalize(relative));

    /// <summary>Full path of an image, with the same restrictions as for an article.</summary>
    public string LocateImage(string root, string relative) => IsImage(relative)
        ? Resolve(root, Checked(relative, relative))
        : throw new ScrivenerException($"This is not a PNG or JPEG image: “{relative}”.");

    private string Resolve(string root, string relative)
    {
        var top = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        var full = Path.GetFullPath(Path.Combine([top, .. relative.Split('/')]));
        return _guard.IsInside(full, top) && _guard.IsReallyInside(full, top)
            ? full
            : throw new ScrivenerException($"The file lies outside the wiki directory: “{relative}”.");
    }

    [GeneratedRegex(@"[<>:""/\\|?*\x00-\x1F]")]
    private static partial Regex ForbiddenCharacters();

    [GeneratedRegex(@"^(?:CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])(?:\.|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ReservedName();
}