using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Abstractions;

namespace Scrivener.Core.Writing.Services;

public sealed class ChangeStoreFactory : IChangeStoreFactory
{
    private readonly ServerOptions _options;
    private readonly IPathGuard _guard;
    private readonly IChangeFiles _files;
    private readonly ISharedFileReader _shared;

    public ChangeStoreFactory(ServerOptions options, IPathGuard guard, IChangeFiles files, ISharedFileReader shared)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(shared);

        _options = options;
        _guard = guard;
        _files = files;
        _shared = shared;
    }

    private static string DefaultBackupDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ScrivenerMcp", "backups");

    public ChangeStore Open(ScrivenerProject project)
    {
        var root = Path.GetFullPath(string.IsNullOrWhiteSpace(_options.BackupDirectory) ? DefaultBackupDirectory : _options.BackupDirectory);
        // In the wiki, backups of articles would show up as articles.
        return _guard.IsInside(root, project.DirectoryPath)
            || (!string.IsNullOrWhiteSpace(_options.WikiRoot) && _guard.IsInside(root, Path.GetFullPath(_options.WikiRoot)))
            ? throw new ScrivenerException("BackupDirectory lies inside the project or the wiki. Set a directory outside them.")
            : new ChangeStore(root, project.Name, project.Identifier, _files, _shared);
    }
}