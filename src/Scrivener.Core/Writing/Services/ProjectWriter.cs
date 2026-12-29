using System.IO.Abstractions;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Common.Models;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Abstractions;
using Scrivener.Core.Writing.Models;


namespace Scrivener.Core.Writing.Services;

/// <summary>
/// The only way to write to the project and the wiki. Order: preconditions → plan in memory → <see cref="WritePolicy"/> → backup →
/// write → validation → journal. An error after writing has started restores the state from before the change.
/// </summary>
public sealed class ProjectWriter
{
    private readonly WritePolicy _policy;
    private readonly IChangeStoreFactory _stores;
    private readonly IChangeFiles _files;
    private readonly ChangeRecovery _recovery;
    private readonly ChangeCommitter _committer;
    private readonly IScrivxParser _scrivx;
    private readonly IDocsChecksum _checksum;
    private readonly ISharedFileReader _shared;

    private readonly IFileSystem _fileSystem;

    public ProjectWriter(
        WritePolicy policy, IChangeStoreFactory stores, IChangeFiles files, ChangeRecovery recovery, ChangeCommitter committer, IScrivxParser scrivx,
        IDocsChecksum checksum, ISharedFileReader shared, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(stores);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(recovery);
        ArgumentNullException.ThrowIfNull(committer);
        ArgumentNullException.ThrowIfNull(scrivx);
        ArgumentNullException.ThrowIfNull(checksum);
        ArgumentNullException.ThrowIfNull(shared);
        ArgumentNullException.ThrowIfNull(fileSystem);

        _fileSystem = fileSystem;
        _policy = policy;
        _stores = stores;
        _files = files;
        _recovery = recovery;
        _committer = committer;
        _scrivx = scrivx;
        _checksum = checksum;
        _shared = shared;
    }

    /// <summary>Performs a change. Returns <c>null</c> when the plan changes nothing.</summary>
    public ChangeEntry? Apply(ScrivenerProject project, ChangeRequest request, Action<ChangePlan> plan)
    {
        _policy.DemandWritable(project.DirectoryPath);
        var store = _stores.Open(project);
        using var exclusive = store.Lock();
        _recovery.RecoverInterrupted(project, store);

        var changePlan = new ChangePlan(path => _files.FullPath(project, path), _checksum, _shared, _fileSystem);
        plan(changePlan);
        var changes = changePlan.GetChanges();
        if (changes.Count == 0)
        {
            return null;
        }

        var scrivxName = Path.GetFileName(project.ScrivxPath);
        var after = _scrivx.Parse(changePlan.Read(scrivxName) ?? throw new ScrivenerException("The .scrivx file must not be deleted."));
        var before = _scrivx.Parse(changePlan.Original(scrivxName)!);
        _policy.Demand(request.Operation, request.DocumentId, scrivxName, changes, before, after, store.IsServerPage);

        // The index is built only from accepted changes. The policy rejects a tool's plan that touches it on its own.
        changes = _committer.WithIndex(project, changes, before, after);
        var known = before.Items.Select(i => i.Id).ToHashSet();
        List<string> directories = [.. after.Items.Where(i => !known.Contains(i.Id)).Select(i => new DocumentFile(i.Id, "").Folder)
            .Where(d => !_fileSystem.Directory.Exists(_files.FullPath(project, d)))];
        return _committer.Commit(project, store, changes, _committer.NewEntry(project, request, changes) with { CreatedDirectories = directories });
    }

    /// <summary>Restores the state from before the last change that has not been undone, provided that nobody has changed these files since.</summary>
    public ChangeEntry UndoLast(ScrivenerProject project)
    {
        _policy.DemandWritable(project.DirectoryPath);
        var store = _stores.Open(project);
        using var exclusive = store.Lock();
        _recovery.RecoverInterrupted(project, store);

        var history = store.History(project.DirectoryPath);
        var undone = history.Select(e => e.Undoes).OfType<string>().ToHashSet();
        var last = history.LastOrDefault(e => e.Undoes is null && !undone.Contains(e.Id))
            ?? throw new ScrivenerException("There is no change to undo in this project.");

        var changes = new List<FileChange>();
        // Scrivener rewrites the index on every close, so a change to it must not block an undo.
        foreach (var file in last.Files.Where(f => f.Path != SearchIndex.Path))
        {
            var current = _files.ReadOrNull(_files.FullPath(project, file.Path));
            if (_files.Hash(current) != file.After)
            {
                throw new ScrivenerException(
                    $"Not undone: the file {file.Path} has changed since that change, and an undo would erase the newer version. " +
                    $"Backup from before the change: {store.BackupPath(last.Backup)}");
            }

            changes.Add(new FileChange(file.Path, current, store.ReadBackup(last, file)));
        }

        foreach (var directory in last.CreatedDirectories.Select(d => _files.FullPath(project, d)).Where(_fileSystem.Directory.Exists))
        {
            var expected = last.Files.Select(f => _files.FullPath(project, f.Path)).ToHashSet();
            if (_fileSystem.Directory.EnumerateFileSystemEntries(directory).FirstOrDefault(f => !expected.Contains(f)) is { } extra)
            {
                throw new ScrivenerException($"Not undone: the file {Path.GetFileName(extra)} was later added to the new document.");
            }
        }

        // An undo is the same change read backwards, so the same policy applies to it.
        var scrivxName = Path.GetFileName(project.ScrivxPath);
        var now = _shared.ReadAllBytes(project.ScrivxPath);
        var then = changes.Find(c => c.Path == scrivxName)?.After ?? now;
        var (restored, written) = (_scrivx.Parse(then), _scrivx.Parse(now));
        _policy.Demand(
            last.Operation, last.DocumentId, scrivxName, [.. changes.Select(c => new FileChange(c.Path, c.After, c.Before))], restored, written, store.IsServerPage);

        var index = _files.ReadOrNull(_files.FullPath(project, SearchIndex.Path));
        var all = last.Files.FirstOrDefault(f => f.Path == SearchIndex.Path) is { } saved && _files.Hash(index) == saved.After
            ? [.. changes.Prepend(new FileChange(SearchIndex.Path, index, store.ReadBackup(last, saved)))]
            : _committer.WithIndex(project, changes, written, restored);

        var request = new ChangeRequest(ToolNames.UndoLastChange, last.Operation, last.DocumentId, last.Document, last.Field, last.After, last.Before);
        return _committer.Commit(project, store, all, _committer.NewEntry(project, request, all) with
        {
            Undoes = last.Id,
            RemovedDirectories = last.CreatedDirectories,
        });
    }
}