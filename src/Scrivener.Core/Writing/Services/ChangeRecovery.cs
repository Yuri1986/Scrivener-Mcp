using System.IO.Abstractions;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Abstractions;
using Scrivener.Core.Writing.Models;

namespace Scrivener.Core.Writing.Services;

/// <summary>Brings a project back to the state from before a change that failed or was interrupted.</summary>
public sealed class ChangeRecovery
{
    private readonly IChangeFiles _files;

    private readonly IFileSystem _fileSystem;

    public ChangeRecovery(IChangeFiles files, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(fileSystem);

        _fileSystem = fileSystem;
        _files = files;
    }

    /// <summary>Returns the project to the state from before a change. <paramref name="cause"/> is <c>null</c> when the process was interrupted.</summary>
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

            foreach (var directory in entry.CreatedDirectories.Select(d => _files.FullPath(project, d)).Where(_fileSystem.Directory.Exists))
            {
                _fileSystem.Directory.Delete(directory);
            }

            store.Discard(entry);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ScrivenerException)
        {
            throw new ScrivenerException(
                $"The write failed ({cause?.Message ?? "interrupted process"}), and so did the automatic restore ({e.Message}). " +
                $"Do not open the project in Scrivener. Backup of the files from before the change: {store.BackupPath(entry.Backup)}", e);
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
        }
    }
}