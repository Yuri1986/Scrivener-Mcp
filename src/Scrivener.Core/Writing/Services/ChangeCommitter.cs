using System.Globalization;
using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Rtf.Abstractions;
using Scrivener.Core.Writing.Abstractions;
using Scrivener.Core.Writing.Models;

namespace Scrivener.Core.Writing.Services;

/// <summary>The write itself: backup → write → validation → journal, with a restore when any step after the backup fails.</summary>
public sealed partial class ChangeCommitter
{
    private readonly WritePolicy _policy;
    private readonly IChangeFiles _files;
    private readonly ChangeRecovery _recovery;
    private readonly TimeProvider _clock;
    private readonly ISearchIndex _searchIndex;
    private readonly IRtfDocumentReader _rtf;
    private readonly IScrivxParser _scrivx;
    private readonly ISharedFileReader _shared;
    private readonly ILogger<ChangeCommitter> _logger;

    private readonly IFileSystem _fileSystem;

    public ChangeCommitter(
        WritePolicy policy, IChangeFiles files, ChangeRecovery recovery, TimeProvider clock, ISearchIndex searchIndex, IRtfDocumentReader rtf,
        IScrivxParser scrivx, ISharedFileReader shared, ILogger<ChangeCommitter> logger, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(recovery);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(searchIndex);
        ArgumentNullException.ThrowIfNull(rtf);
        ArgumentNullException.ThrowIfNull(scrivx);
        ArgumentNullException.ThrowIfNull(shared);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(fileSystem);

        _fileSystem = fileSystem;
        _policy = policy;
        _files = files;
        _recovery = recovery;
        _clock = clock;
        _searchIndex = searchIndex;
        _rtf = rtf;
        _scrivx = scrivx;
        _shared = shared;
        _logger = logger;
    }

    /// <summary>Adds the <c>search.indexes</c> update at the start, so that .scrivx remains last.</summary>
    private IReadOnlyList<FileChange> WithIndex(
        ScrivenerProject project, IReadOnlyList<FileChange> changes, ScrivxContent before, ScrivxContent after)
    {
        return _files.ReadOrNull(_files.FullPath(project, SearchIndex.Path)) is not { } index
            || _searchIndex.Update(index, changes, before, after, Read) is not { } updated
            ? changes
            : [new FileChange(SearchIndex.Path, index, updated), .. changes];
        byte[]? Read(string path) => changes.FirstOrDefault(c => c.Path == path) is { } change ? change.After : _files.ReadOrNull(_files.FullPath(project, path));
    }

    /// <summary>
    /// Adds the search index to an accepted change, then backs up, writes, validates and journals it. An error after writing has started restores
    /// the state from before it.
    /// </summary>
    public ChangeEntry Commit(ScrivenerProject project, ChangeStore store, ChangeRequest request, AcceptedChange accepted)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(accepted);

        // The index is built only from accepted changes. The policy rejects a tool's plan that touches it on its own.
        var changes = accepted.Index is { } index ? [index, .. accepted.Files] : WithIndex(project, accepted.Files, accepted.Before, accepted.After);
        var entry = NewEntry(project, request, changes) with
        {
            CreatedDirectories = accepted.CreatedDirectories,
            RemovedDirectories = accepted.RemovedDirectories,
            Undoes = accepted.Undoes,
        };

        var missingBefore = MissingDirectories(project);
        try
        {
            store.SaveBackup(entry, changes, Path.GetFileName(project.ScrivxPath), _shared.ReadAllBytes(project.ScrivxPath));
            // Final check right before writing: the plan was made a moment earlier.
            _policy.DemandWritable(project.DirectoryPath);
            foreach (var change in changes)
            {
                if (_files.Hash(_files.ReadOrNull(_files.FullPath(project, change.Path))) != _files.Hash(change.Before))
                {
                    throw new ScrivenerException($"The file {change.Path} changed during the operation. Nothing was written.");
                }
            }
        }
        catch
        {
            // Nothing has reached the project, so the backup is of no use. Removing it must not hide why the change stopped.
            _recovery.Forget(store, entry);
            throw;
        }

        try
        {
            foreach (var directory in entry.CreatedDirectories)
            {
                _fileSystem.Directory.CreateDirectory(_files.FullPath(project, directory));
            }

            foreach (var change in changes)
            {
                _files.Put(_files.FullPath(project, change.Path), change.After);
            }

            foreach (var directory in entry.RemovedDirectories.Select(d => _files.FullPath(project, d)).Where(_fileSystem.Directory.Exists))
            {
                _fileSystem.Directory.Delete(directory);
            }

            Validate(project, changes, missingBefore);
            store.Journal.Append(entry);
        }
        catch (Exception e)
        {
            _recovery.Restore(project, store, entry, e);
            var reason = e.GetType().Name;
            RolledBack(entry.Id, entry.Operation, entry.DocumentId, reason);
            throw new ScrivenerException($"The write failed and was rolled back: {e.Message}", e);
        }

        try
        {
            store.Complete(entry);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The change is written and in the journal. The mark that stays is settled before the next write.
            var reason = e.GetType().Name;
            MarkLeft(entry.Id, store.BackupPath(entry.Backup), reason);
        }

        Written(entry.Id, entry.Operation, entry.DocumentId, entry.Files.Count);
        return entry;
    }

    private ChangeEntry NewEntry(ScrivenerProject project, ChangeRequest request, IReadOnlyList<FileChange> changes)
    {
        var id = Guid.NewGuid().ToString("N")[..8];
        var time = _clock.GetLocalNow();
        return new ChangeEntry
        {
            Id = id,
            Time = time,
            Tool = request.Tool,
            Operation = request.Operation,
            DocumentId = request.DocumentId,
            Document = request.Document,
            Field = request.Field,
            Before = request.Before,
            After = request.After,
            Project = project.DirectoryPath,
            Backup = $"{time.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture)}-{id}",
            Wiki = request.Wiki,
            Files = [.. changes.Select(c => new ChangedFile(c.Path, _files.Hash(c.Before), _files.Hash(c.After)))],
        };
    }

    private void Validate(ScrivenerProject project, IReadOnlyList<FileChange> changes, HashSet<string> missingBefore)
    {
        foreach (var change in changes)
        {
            var content = _files.ReadOrNull(_files.FullPath(project, change.Path));
            if (_files.Hash(content) != _files.Hash(change.After))
            {
                throw new ScrivenerException($"After the write, the file {change.Path} does not have the content it should.");
            }

            if (content is not null && change.Path.EndsWith(".rtf", StringComparison.Ordinal))
            {
                _rtf.Read(content);
            }
        }

        var written = _scrivx.Parse(_shared.ReadAllBytes(project.ScrivxPath));
        if (written.Items.GroupBy(i => i.Id, StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1))
        {
            throw new ScrivenerException("After the write, the binder has duplicate UUIDs.");
        }

        if (MissingDirectories(project).Except(missingBefore).FirstOrDefault() is { } missing)
        {
            throw new ScrivenerException($"After the write, the data directory of document {missing} is missing.");
        }
    }

    /// <summary>Items without a data directory. Main folders never have one and a git clone loses empty ones, so only the increase counts.</summary>
    private HashSet<string> MissingDirectories(ScrivenerProject project) =>
        [.. _scrivx.Parse(_shared.ReadAllBytes(project.ScrivxPath)).Items.Select(i => i.Id)
            .Where(id => !_fileSystem.Directory.Exists(_files.FullPath(project, new DocumentFile(id, "").Folder)))];

    [LoggerMessage(Level = LogLevel.Information, Message = "The change {ChangeId} is written: {Operation} on the document {DocumentId}, {Files} files.")]
    private partial void Written(string changeId, WriteOperation operation, string documentId, int files);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The change {ChangeId} failed and was rolled back: {Operation} on the document {DocumentId} ({Reason}).")]
    private partial void RolledBack(string changeId, WriteOperation operation, string documentId, string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The change {ChangeId} is written, but its backup in {Backup} still carries the mark of an unfinished change ({Reason}).")]
    private partial void MarkLeft(string changeId, string backup, string reason);
}