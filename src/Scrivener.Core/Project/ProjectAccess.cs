using System.Diagnostics;
using Scrivener.Core.Configuration;
using Scrivener.Core.IO;

namespace Scrivener.Core.Project;

public interface IScrivenerProcessDetector
{
    bool IsRunning();
}

public sealed class ScrivenerProcessDetector : IScrivenerProcessDetector
{
    public bool IsRunning()
    {
        var processes = Process.GetProcessesByName("Scrivener");
        foreach (var process in processes)
        {
            process.Dispose();
        }

        return processes.Length > 0;
    }
}

public enum OpenState
{
    Closed,

    /// <summary>Scrivener is running, but this project has no lock file.</summary>
    ScrivenerRunning,

    /// <summary>
    /// <c>Files/user.lock</c> exists, but Scrivener is not running here: it is left over from a crash or the project is open on another computer.
    /// </summary>
    Locked,

    /// <summary><c>Files/user.lock</c> exists and Scrivener is running.</summary>
    Open,
}

/// <summary>Limits of access to projects and information about their surroundings.</summary>
public sealed class ProjectAccess(ServerOptions options, IScrivenerProcessDetector processes)
{
    /// <summary>Returns the full path if, after resolving links, it lies in one of the <c>ProjectRoots</c>.</summary>
    public string Authorize(string path)
    {
        if (options.ProjectRoots.Count == 0)
        {
            throw new ScrivenerException("ProjectRoots is not configured, so no project is available.");
        }

        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        if (!options.ProjectRoots.Any(root => PathGuard.IsReallyInside(full, root)))
        {
            throw new ScrivenerException($"The path lies outside ProjectRoots: {full}");
        }

        return full;
    }

    public IReadOnlyList<string> FindProjects()
    {
        var enumeration = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
        var result = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        var pending = new Stack<string>(options.ProjectRoots.Select(Path.GetFullPath).Where(Directory.Exists));
        while (pending.TryPop(out var directory))
        {
            if (IsProject(directory))
            {
                result.Add(directory);
                continue;
            }

            foreach (var child in Directory.EnumerateDirectories(directory, "*", enumeration))
            {
                pending.Push(child);
            }
        }

        return [.. result];

        static bool IsProject(string path) =>
            path.EndsWith(".scriv", StringComparison.OrdinalIgnoreCase) && Directory.EnumerateFiles(path, "*.scrivx").Any();
    }

    public OpenState GetOpenState(string projectDirectory) =>
        (File.Exists(Path.Combine(projectDirectory, "Files", "user.lock")), processes.IsRunning()) switch
        {
            (true, true) => OpenState.Open,
            (true, false) => OpenState.Locked,
            (false, true) => OpenState.ScrivenerRunning,
            (false, false) => OpenState.Closed,
        };

    /// <summary>Warnings about the project's surroundings; none of them blocks reading.</summary>
    public static IReadOnlyList<string> GetWarnings(string projectDirectory)
    {
        var warnings = new List<string>();
        if (PathGuard.IsSynchronized(projectDirectory))
        {
            warnings.Add("The project lies in a synced folder (OneDrive or Dropbox). Syncing may create conflict copies.");
        }

        const FileAttributes recallOnDataAccess = (FileAttributes)0x400000;
        if (Directory.EnumerateFiles(projectDirectory, "*", SearchOption.AllDirectories)
            .Any(f => (File.GetAttributes(f) & (FileAttributes.Offline | recallOnDataAccess)) != 0))
        {
            warnings.Add("Some project files exist only in the cloud. Reading may take longer or fail without a network connection.");
        }

        if (!HasKnownFormat(projectDirectory))
        {
            warnings.Add("Unknown format version (Files/version.txt is not 23). The format has been verified only for Scrivener 3.1.6.");
        }

        return warnings;
    }

    internal static bool HasKnownFormat(string projectDirectory)
    {
        var version = Path.Combine(projectDirectory, "Files", "version.txt");
        return File.Exists(version) && File.ReadAllText(version).Trim() == "23";
    }

    internal static bool SamePath(string a, string b) => string.Equals(a, b, PathGuard.Comparison);
}
