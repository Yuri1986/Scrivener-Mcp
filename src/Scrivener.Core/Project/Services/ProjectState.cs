using System.IO.Abstractions;
using System.Text;

using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Models;

namespace Scrivener.Core.Project.Services;

/// <summary>What the surroundings of a project say about it: whether Scrivener has it open, its format, and what may disturb reading.</summary>
public sealed class ProjectState
{
    private readonly IScrivenerProcessDetector _processes;
    private readonly IPathGuard _paths;
    private readonly ISharedFileReader _files;
    private readonly IFileSystem _fileSystem;

    public ProjectState(IScrivenerProcessDetector processes, IPathGuard paths, ISharedFileReader files, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(processes);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(fileSystem);

        _processes = processes;
        _paths = paths;
        _files = files;
        _fileSystem = fileSystem;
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

    /// <summary>Whether the project has the format version this server was verified with.</summary>
    public bool HasKnownFormat(string projectDirectory)
    {
        var version = Path.Combine(projectDirectory, "Files", "version.txt");
        return _fileSystem.File.Exists(version) && Encoding.UTF8.GetString(_files.ReadAllBytes(version)).Trim() == "23";
    }
}
