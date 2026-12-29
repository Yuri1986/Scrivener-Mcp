using System.IO.Abstractions;
using System.Text.Json;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.IO.Services;
using Scrivener.Core.Writing.Abstractions;
using Scrivener.Core.Writing.Models;

namespace Scrivener.Core.Writing.Services;

/// <summary>Backups and the journal of one project: <c>BackupDirectory/project-identifier/</c>.</summary>
public sealed class ChangeStore
{
    internal const string PendingFile = "pending.json";
    private const string CompletedFile = "change.json";

    private readonly string _directory;
    private readonly IChangeFiles _files;
    private readonly ISharedFileReader _shared;
    private readonly IDurableFiles _durable;

    private readonly IFileSystem _fileSystem;
    private readonly IPathGuard _paths;

    internal ChangeStore(
        string root, string projectName, string identifier, IChangeFiles files, ISharedFileReader shared, IDurableFiles durable, IFileSystem fileSystem,
        IPathGuard paths, IScrivenerIds ids)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(ids);

        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(projectName);
        ArgumentNullException.ThrowIfNull(identifier);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(shared);
        ArgumentNullException.ThrowIfNull(durable);
        ArgumentNullException.ThrowIfNull(fileSystem);

        _fileSystem = fileSystem;
        _files = files;
        _shared = shared;
        _durable = durable;
        _paths = paths;
        // The identifier comes from a file, so before it becomes part of a path it must prove to be a GUID.
        var key = ids.IsValid(identifier)
            ? identifier.Trim().ToLowerInvariant()[..8]
            : throw new ScrivenerException("The project has no valid identifier, so writing is on hold.");
        // Renaming a project must not cut it off from its history.
        _directory = (_fileSystem.Directory.Exists(root) ? _fileSystem.Directory.EnumerateDirectories(root, $"*-{key}").Order(StringComparer.Ordinal).FirstOrDefault() : null)
            ?? Path.Combine(root, $"{projectName}-{key}");
        Journal = new ChangeJournal(Path.Combine(_directory, "changelog.jsonl"), shared, durable, fileSystem);
    }

    internal ChangeJournal Journal { get; }

    public string BackupPath(string backup) => Path.Combine(_directory, backup);

    /// <summary>Claude Desktop may start several server processes; only one writes at a time.</summary>
    public FileStream Lock()
    {
        _fileSystem.Directory.CreateDirectory(_directory);
        try
        {
            return new FileStream(Path.Combine(_directory, ".lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException e)
        {
            throw new ScrivenerException("Another server process is writing to this project right now. Try again in a moment.", e);
        }
    }

    /// <summary>Pages are changed only by the one who created them; a pull also changes documents that an article was made from.</summary>
    public bool IsServerPage(WriteOperation operation, string id) => Effective().Any(e => e.DocumentId == id
        && (operation is WriteOperation.PullFromWiki or WriteOperation.ResolveDifferences
            ? e.Operation is WriteOperation.ImportFromWiki or WriteOperation.ExportToWiki
            : e.Operation == WriteOperation.CreatePage));

    public void SaveBackup(ChangeEntry entry, IReadOnlyList<FileChange> changes, string scrivxName, byte[] scrivx)
    {
        var target = BackupPath(entry.Backup);
        _fileSystem.Directory.CreateDirectory(target);
        // .scrivx always goes to the backup, even when the change does not touch it.
        foreach (var (path, content) in changes.Where(c => c.Path != scrivxName).Select(c => (c.Path, c.Before)).Prepend((scrivxName, scrivx)))
        {
            if (content is not null)
            {
                var file = InBackup(target, path);
                _fileSystem.Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                _durable.Create(file, content);
            }
        }

        // The mark comes last: once it is there, the backup is complete, and nothing has reached the project yet.
        _durable.Create(Path.Combine(target, PendingFile), JsonSerializer.SerializeToUtf8Bytes(entry, ChangeJournal.Json));
    }

    public byte[]? ReadBackup(ChangeEntry entry, ChangedFile file)
    {
        if (file.Before is null)
        {
            return null;
        }

        var content = _files.ReadOrNull(InBackup(BackupPath(entry.Backup), file.Path));
        return _files.Hash(content) == file.Before
            ? content
            : throw new ScrivenerException($"The backup of {file.Path} in {BackupPath(entry.Backup)} is damaged or missing.");
    }

    /// <summary>
    /// Changes of this project that started and were not settled. A mark that cannot be read stops the server, because it cannot tell what that
    /// change did, nor to which project.
    /// </summary>
    public IReadOnlyList<ChangeEntry> Pending(string projectDirectory) =>
    [
        .. PendingFiles().Select(f => ReadPending(f) ?? throw new ScrivenerException(
            $"The record of an unfinished change cannot be read: {f}. The server cannot tell whether that change reached the project, so writing is on hold. " +
            $"Compare the project with the files in that folder, then delete the file {PendingFile} there."))
            .Where(e => _paths.Same(e.Project, projectDirectory)),
    ];

    /// <summary>Whether a change of this project started and was neither finished nor rolled back, so the project may hold a part of it.</summary>
    public bool HasUnfinished(string projectDirectory)
    {
        var journal = Journal.Read();
        return PendingFiles().Select(ReadPending).Any(e =>
            e is null || (_paths.Same(e.Project, projectDirectory) && !journal.Any(written => written.Id == e.Id)));
    }

    public void Complete(ChangeEntry entry) => _fileSystem.File.Move(
        Path.Combine(BackupPath(entry.Backup), PendingFile), Path.Combine(BackupPath(entry.Backup), CompletedFile), overwrite: true);

    /// <summary>Deletes the backup of a change that is not in the project. The project is then byte for byte the same as in the backup.</summary>
    public void Discard(ChangeEntry entry)
    {
        if (_fileSystem.Directory.Exists(BackupPath(entry.Backup)))
        {
            _fileSystem.Directory.Delete(BackupPath(entry.Backup), recursive: true);
        }
    }

    private IEnumerable<string> PendingFiles() => !_fileSystem.Directory.Exists(_directory)
        ? []
        : _fileSystem.Directory.EnumerateDirectories(_directory).Select(d => Path.Combine(d, PendingFile)).Where(_fileSystem.File.Exists).Order(StringComparer.Ordinal);

    /// <summary>The change a mark describes; <c>null</c> when the mark is empty, cut short or not a change.</summary>
    private ChangeEntry? ReadPending(string path)
    {
        try
        {
            return JsonSerializer.Deserialize<ChangeEntry>(_shared.ReadAllBytes(path), ChangeJournal.Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Wiki files are backed up in the <c>wiki</c> subdirectory, because a colon cannot be part of a name.</summary>
    private static string InBackup(string backup, string path) => Path.Combine(
        [backup, .. (path.StartsWith(WikiPaths.Prefix, StringComparison.Ordinal) ? $"wiki/{path[WikiPaths.Prefix.Length..]}" : path).Split('/')]);

    /// <summary>Changes of one project, from the oldest. One backup directory may hold the journal of a project that was moved.</summary>
    public IReadOnlyList<ChangeEntry> History(string projectDirectory) =>
        [.. Journal.Read().Where(e => _paths.Same(e.Project, projectDirectory))];

    /// <summary>Changes of one project that are still in effect.</summary>
    public IEnumerable<ChangeEntry> EffectiveHistory(string projectDirectory) => Effective(History(projectDirectory));

    /// <summary>Changes in the journal that are still in effect.</summary>
    public IEnumerable<ChangeEntry> Effective() => Effective(Journal.Read());

    /// <summary>Changes still in effect: without undos and without undone ones.</summary>
    private static IEnumerable<ChangeEntry> Effective(IReadOnlyList<ChangeEntry> entries)
    {
        var undone = entries.Select(e => e.Undoes).OfType<string>().ToHashSet();
        return entries.Where(e => e.Undoes is null && !undone.Contains(e.Id));
    }
}