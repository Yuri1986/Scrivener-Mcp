using System.IO.Abstractions;
using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.IO.Services;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Models;

namespace Scrivener.Core.Project.Services;

/// <summary>Limits of access to projects and information about their surroundings.</summary>
public sealed class ProjectAccess
{
    private readonly ServerOptions _options;
    private readonly IScrivenerProcessDetector _processes;
    private readonly IPathGuard _paths;

    private readonly ISharedFileReader _files;
    private readonly IFileSystem _fileSystem;

    public ProjectAccess(ServerOptions options, IScrivenerProcessDetector processes, IPathGuard paths, ISharedFileReader files, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(processes);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(fileSystem);

        _files = files;
        _fileSystem = fileSystem;
        _options = options;
        _processes = processes;
        _paths = paths;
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

    public OpenState GetOpenState(string projectDirectory) =>
        (_fileSystem.File.Exists(Path.Combine(projectDirectory, "Files", "user.lock")), _processes.IsRunning()) switch
        {
            (true, true) => OpenState.Open,
            (true, false) => OpenState.Locked,
            (false, true) => OpenState.ScrivenerRunning,
            (false, false) => OpenState.Closed,
        };

    /// <summary>Warnings about the project's surroundings; none of them blocks reading.</summary>
    public IReadOnlyList<string> GetWarnings(string projectDirectory)
    {
        var warnings = new List<string>();
        if (_paths.IsSynchronized(projectDirectory))
        {
            warnings.Add("The project lies in a synced folder (OneDrive or Dropbox). Syncing may create conflict copies.");
        }

        const FileAttributes recallOnDataAccess = (FileAttributes)0x400000;
        if (_fileSystem.Directory.EnumerateFiles(projectDirectory, "*", SearchOption.AllDirectories)
            .Any(f => (_fileSystem.File.GetAttributes(f) & (FileAttributes.Offline | recallOnDataAccess)) != 0))
        {
            warnings.Add("Some project files exist only in the cloud. Reading may take longer or fail without a network connection.");
        }

        if (!HasKnownFormat(projectDirectory))
        {
            warnings.Add("Unknown format version (Files/version.txt is not 23). The format has been verified only for Scrivener 3.1.6.");
        }

        return warnings;
    }

    internal bool HasKnownFormat(string projectDirectory)
    {
        var version = Path.Combine(projectDirectory, "Files", "version.txt");
        return _fileSystem.File.Exists(version) && Encoding.UTF8.GetString(_files.ReadAllBytes(version)).Trim() == "23";
    }

    internal static bool SamePath(string a, string b) => string.Equals(a, b, PathGuard.Comparison);
}