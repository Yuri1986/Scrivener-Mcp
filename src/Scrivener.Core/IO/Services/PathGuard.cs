using System.IO.Abstractions;

using Scrivener.Core.IO.Abstractions;

namespace Scrivener.Core.IO.Services;

/// <summary>Compares paths and makes sure they do not leave the allowed directory.</summary>
public sealed class PathGuard : IPathGuard
{
    private static readonly StringComparison Comparison =
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    private static readonly string[] OneDriveVariables = ["OneDrive", "OneDriveConsumer", "OneDriveCommercial"];

    private readonly IFileSystem _fileSystem;
    private readonly ISystemEnvironment _environment;

    public PathGuard(IFileSystem fileSystem, ISystemEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(environment);

        _fileSystem = fileSystem;
        _environment = environment;
    }

    public bool Same(string a, string b) => string.Equals(a, b, Comparison);

    /// <summary>Whether the path, after resolving links, lies in the directory <paramref name="root"/> or is that directory.</summary>
    public bool IsReallyInside(string path, string root) =>
        IsInside(ResolveLinks(Path.GetFullPath(path)), ResolveLinks(Path.GetFullPath(root)));

    /// <summary>Compares the paths alone, without resolving links.</summary>
    public bool IsInside(string path, string root)
    {
        root = Path.TrimEndingDirectorySeparator(root);
        return path.Equals(root, Comparison)
            || path.StartsWith(Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar, Comparison);
    }

    public bool IsSynchronized(string path) =>
        path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Any(s => s.StartsWith("OneDrive", StringComparison.OrdinalIgnoreCase) || s.StartsWith("Dropbox", StringComparison.OrdinalIgnoreCase))
        || OneDriveVariables
            .Select(_environment.Variable)
            .Any(root => !string.IsNullOrEmpty(root) && IsInside(path, Path.GetFullPath(root)));

    private string ResolveLinks(string path)
    {
        var root = Path.GetPathRoot(path) ?? "";
        var resolved = root;
        foreach (var segment in path[root.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            resolved = Path.Combine(resolved, segment);
            IFileSystemInfo entry = _fileSystem.Directory.Exists(resolved) ? _fileSystem.DirectoryInfo.New(resolved) : _fileSystem.FileInfo.New(resolved);
            if (entry is { LinkTarget: not null } link)
            {
                resolved = link.ResolveLinkTarget(returnFinalTarget: true)?.FullName ?? resolved;
            }
        }

        return Path.TrimEndingDirectorySeparator(resolved);
    }
}