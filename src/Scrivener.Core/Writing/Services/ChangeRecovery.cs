using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Abstractions;
using Scrivener.Core.Writing.Models;

namespace Scrivener.Core.Writing.Services;

/// <summary>Brings a project back to the state from before a change that failed or was interrupted.</summary>
public sealed partial class ChangeRecovery
{
    private readonly IChangeFiles _files;
    private readonly ILogger<ChangeRecovery> _logger;

    private readonly IFileSystem _fileSystem;

    public ChangeRecovery(IChangeFiles files, ILogger<ChangeRecovery> logger, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(fileSystem);

        _fileSystem = fileSystem;
        _files = files;
        _logger = logger;
    }

    /// <summary>
    /// Returns the project to the state from before a change, and gives up the backup only after every file has proved to be back.
    /// <paramref name="cause"/> is <c>null</c> when the process was interrupted.
    /// </summary>
    public void Restore(ScrivenerProject project, ChangeStore store, ChangeEntry entry, Exception? cause)
    {
        try
        {
            foreach (var directory in entry.RemovedDirectories)
            {
                _fileSystem.Directory.CreateDirectory(_files.FullPath(project, directory));
            }

            foreach (var file in entry.Files.Reverse())
            {
                _files.Put(_files.FullPath(project, file.Path), store.ReadBackup(entry, file));
            }

            foreach (var file in entry.Files)
            {
                if (_files.Hash(_files.ReadOrNull(_files.FullPath(project, file.Path))) != file.Before)
                {
                    throw new ScrivenerException($"the file {file.Path} does not have its earlier content after the restore");
                }
            }

            foreach (var directory in entry.CreatedDirectories.Select(d => _files.FullPath(project, d)).Where(_fileSystem.Directory.Exists))
            {
                _fileSystem.Directory.Delete(directory);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ScrivenerException)
        {
            var backup = store.BackupPath(entry.Backup);
            RestoreFailed(entry.Id, backup);
            throw new ScrivenerException(
                $"The write failed ({cause?.Message ?? "interrupted process"}), and so did the automatic restore ({e.Message}). " +
                $"Do not open the project in Scrivener. Backup of the files from before the change: {backup}",
                cause is null ? e : new AggregateException(cause, e));
        }

        Forget(store, entry);
    }

    /// <summary>
    /// Removes the backup of a change that is not in the project. A backup that cannot be removed is no reason to fail:
    /// the project is as it was, and the next write settles what is left.
    /// </summary>
    public void Forget(ChangeStore store, ChangeEntry entry)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(entry);

        try
        {
            store.Discard(entry);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            var reason = e.GetType().Name;
            BackupLeft(entry.Id, store.BackupPath(entry.Backup), reason);
        }
    }

    /// <summary>Settles a change during which the server stopped working: the project returns to the state from before it.</summary>
    public void RecoverInterrupted(ScrivenerProject project, ChangeStore store)
    {
        foreach (var entry in store.Pending().Where(e => ProjectAccess.SamePath(e.Project, project.DirectoryPath)))
        {
            if (store.Journal.Read().Any(e => e.Id == entry.Id))
            {
                store.Complete(entry);
                continue;
            }

            foreach (var file in entry.Files)
            {
                var hash = _files.Hash(_files.ReadOrNull(_files.FullPath(project, file.Path)));
                if (hash != file.Before && hash != file.After)
                {
                    throw new ScrivenerException(
                        $"The previous write was interrupted, and the file {file.Path} has changed since then. The server cannot tell which version is right. " +
                        $"Compare it with the backup in {store.BackupPath(entry.Backup)}, then delete the file {ChangeStore.PendingFile} there.");
                }
            }

            Restore(project, store, entry, cause: null);
            Recovered(entry.Id, entry.Operation);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The change {ChangeId} ({Operation}) was interrupted. The project is back in the state from before it.")]
    private partial void Recovered(string changeId, WriteOperation operation);

    [LoggerMessage(Level = LogLevel.Error, Message = "The restore of the change {ChangeId} failed. The files from before it are in {Backup}.")]
    private partial void RestoreFailed(string changeId, string backup);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The backup of the change {ChangeId} could not be removed from {Backup} ({Reason}). The change is not in the project.")]
    private partial void BackupLeft(string changeId, string backup, string reason);
}