using System.IO.Abstractions;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.IO.Abstractions;

namespace Scrivener.Core.Project.Services;

/// <summary>Limits of access to projects: which directories hold them, and which paths lie inside.</summary>
public sealed class ProjectAccess
{
    private readonly ServerOptions _options;
    private readonly IPathGuard _paths;
    private readonly IFileSystem _fileSystem;

    public ProjectAccess(ServerOptions options, IPathGuard paths, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(fileSystem);

        _options = options;
        _paths = paths;
        _fileSystem = fileSystem;
    }

    /// <summary>Returns the full path if, after resolving links, it lies in one of the <c>ProjectRoots</c>.</summary>
    public string Authorize(string path)
    {
        if (_options.ProjectRoots.Count == 0)
        {
            throw new ScrivenerException("ProjectRoots is not configured, so no project is available.");
        }

        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        return !_options.ProjectRoots.Any(root => _paths.IsReallyInside(full, root))
            ? throw new ScrivenerException($"The path lies outside ProjectRoots: {full}")
            : full;
    }

    public IReadOnlyList<string> FindProjects()
    {
        var enumeration = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
        var result = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        var pending = new Stack<string>(_options.ProjectRoots.Select(Path.GetFullPath).Where(_fileSystem.Directory.Exists));
        while (pending.TryPop(out var directory))
        {
            if (IsProject(directory))
            {
                result.Add(directory);
                continue;
            }

            foreach (var child in _fileSystem.Directory.EnumerateDirectories(directory, "*", enumeration))
            {
                pending.Push(child);
            }
        }

        return [.. result];

        bool IsProject(string path) =>
            path.EndsWith(".scriv", StringComparison.OrdinalIgnoreCase) && _fileSystem.Directory.EnumerateFiles(path, "*.scrivx").Any();
    }
}
