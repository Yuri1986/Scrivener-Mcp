using System.IO.Abstractions;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.Project.Services;

namespace Scrivener.Core.Writing.Services;

public sealed class ChangeStoreFactory
{
    private readonly ServerOptions _options;
    private readonly IPathGuard _guard;
    private readonly ChangeFiles _files;
    private readonly ISharedFileReader _shared;
    private readonly IDurableFiles _durable;

    private readonly IFileSystem _fileSystem;
    private readonly ScrivenerIds _ids;

    public ChangeStoreFactory(
        ServerOptions options, IPathGuard guard, ChangeFiles files, ISharedFileReader shared, IDurableFiles durable, IFileSystem fileSystem,
        ScrivenerIds ids)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(shared);
        ArgumentNullException.ThrowIfNull(durable);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(ids);

        _options = options;
        _guard = guard;
        _files = files;
        _shared = shared;
        _durable = durable;
        _fileSystem = fileSystem;
        _ids = ids;
    }

    private static string DefaultBackupDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ScrivenerMcp", "backups");

    /// <summary>The backups and the journal of a project. A backup directory inside the project or the wiki is refused.</summary>
    public ChangeStore Open(ScrivenerProject project)
    {
        // A relative path would point into the working directory, which Claude Desktop sets, e.g. to System32.
        if (!string.IsNullOrWhiteSpace(_options.BackupDirectory) && !Path.IsPathFullyQualified(_options.BackupDirectory))
        {
            throw new ScrivenerException($"BackupDirectory in the settings is not a full path: “{_options.BackupDirectory}”. "
                + "Set a full path, or remove the setting to use the default directory.");
        }

        var root = Path.GetFullPath(string.IsNullOrWhiteSpace(_options.BackupDirectory) ? DefaultBackupDirectory : _options.BackupDirectory);
        // In the wiki, backups of articles would show up as articles.
        return _guard.IsInside(root, project.DirectoryPath)
            || (!string.IsNullOrWhiteSpace(_options.WikiRoot) && _guard.IsInside(root, Path.GetFullPath(_options.WikiRoot)))
            ? throw new ScrivenerException("BackupDirectory lies inside the project or the wiki. Set a directory outside them.")
            : new ChangeStore(root, project.Name, project.Identifier, _files, _shared, _durable, _fileSystem, _guard, _ids);
    }
}