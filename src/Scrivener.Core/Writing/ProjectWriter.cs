using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Scrivener.Core.Configuration;
using Scrivener.Core.IO;
using Scrivener.Core.Project;
using Scrivener.Core.Rtf;

namespace Scrivener.Core.Writing;

/// <summary>Description of a change for the journal.</summary>
public sealed record ChangeRequest(
    string Tool, WriteOperation Operation, string DocumentId, string Document, string Field, string? Before, string? After, WikiState? Wiki = null);

/// <summary>
/// The only way to write to the project and the wiki. Order: preconditions → plan in memory → <see cref="WritePolicy"/> → backup →
/// write → validation → journal. An error after writing has started restores the state from before the change.
/// </summary>
public sealed class ProjectWriter(ServerOptions options, WritePolicy policy, IFileWriter files)
{
    private const string PendingFile = "pending.json";
    private const string CompletedFile = "change.json";

    public static string DefaultBackupDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ScrivenerMcp", "backups");

    /// <summary>Performs a change. Returns <c>null</c> when the plan changes nothing.</summary>
    public ChangeEntry? Apply(ScrivenerProject project, ChangeRequest request, Action<ChangePlan> plan)
    {
        policy.DemandWritable(project.DirectoryPath);
        var store = OpenStore(project);
        using var exclusive = store.Lock();
        RecoverInterrupted(project, store);

        var changePlan = new ChangePlan(path => FullPath(project, path));
        plan(changePlan);
        var changes = changePlan.GetChanges();
        if (changes.Count == 0)
        {
            return null;
        }

        var scrivxName = Path.GetFileName(project.ScrivxPath);
        var after = ScrivxParser.Parse(changePlan.Read(scrivxName) ?? throw new ScrivenerException("The .scrivx file must not be deleted."));
        var before = ScrivxParser.Parse(changePlan.Original(scrivxName)!);
        policy.Demand(request.Operation, request.DocumentId, scrivxName, changes, before, after, store.IsServerPage);

        // The index is built only from accepted changes. The policy rejects a tool's plan that touches it on its own.
        changes = WithIndex(project, changes, before, after);
        var known = before.Items.Select(i => i.Id).ToHashSet();
        List<string> directories = [.. after.Items.Where(i => !known.Contains(i.Id)).Select(i => $"Files/Data/{i.Id}")
            .Where(d => !Directory.Exists(FullPath(project, d)))];
        return Commit(project, store, changes, NewEntry(project, request, changes) with { CreatedDirectories = directories });
    }

    /// <summary>Restores the state from before the last change that has not been undone, provided that nobody has changed these files since.</summary>
    public ChangeEntry UndoLast(ScrivenerProject project)
    {
        policy.DemandWritable(project.DirectoryPath);
        var store = OpenStore(project);
        using var exclusive = store.Lock();
        RecoverInterrupted(project, store);

        var history = History(project);
        var undone = history.Select(e => e.Undoes).OfType<string>().ToHashSet();
        var last = history.LastOrDefault(e => e.Undoes is null && !undone.Contains(e.Id))
            ?? throw new ScrivenerException("There is no change to undo in this project.");

        var changes = new List<FileChange>();
        // Scrivener rewrites the index on every close, so a change to it must not block an undo.
        foreach (var file in last.Files.Where(f => f.Path != SearchIndex.Path))
        {
            var current = ReadOrNull(FullPath(project, file.Path));
            if (Hash(current) != file.After)
            {
                throw new ScrivenerException(
                    $"Not undone: the file {file.Path} has changed since that change, and an undo would erase the newer version. " +
                    $"Backup from before the change: {store.BackupPath(last.Backup)}");
            }

            changes.Add(new FileChange(file.Path, current, store.ReadBackup(last, file)));
        }

        foreach (var directory in last.CreatedDirectories.Select(d => FullPath(project, d)).Where(Directory.Exists))
        {
            var expected = last.Files.Select(f => FullPath(project, f.Path)).ToHashSet();
            if (Directory.EnumerateFileSystemEntries(directory).FirstOrDefault(f => !expected.Contains(f)) is { } extra)
            {
                throw new ScrivenerException($"Not undone: the file {Path.GetFileName(extra)} was later added to the new document.");
            }
        }

        // An undo is the same change read backwards, so the same policy applies to it.
        var scrivxName = Path.GetFileName(project.ScrivxPath);
        var now = SharedFile.ReadAllBytes(project.ScrivxPath);
        var then = changes.Find(c => c.Path == scrivxName)?.After ?? now;
        var (restored, written) = (ScrivxParser.Parse(then), ScrivxParser.Parse(now));
        policy.Demand(
            last.Operation, last.DocumentId, scrivxName, [.. changes.Select(c => new FileChange(c.Path, c.After, c.Before))], restored, written, store.IsServerPage);

        var index = ReadOrNull(FullPath(project, SearchIndex.Path));
        var all = last.Files.FirstOrDefault(f => f.Path == SearchIndex.Path) is { } saved && Hash(index) == saved.After
            ? [.. changes.Prepend(new FileChange(SearchIndex.Path, index, store.ReadBackup(last, saved)))]
            : WithIndex(project, changes, written, restored);

        var request = new ChangeRequest("undo_last_change", last.Operation, last.DocumentId, last.Document, last.Field, last.After, last.Before);
        return Commit(project, store, all, NewEntry(project, request, all) with
        {
            Undoes = last.Id,
            RemovedDirectories = last.CreatedDirectories,
        });
    }

    /// <summary>Adds the <c>search.indexes</c> update at the start, so that .scrivx remains last.</summary>
    private IReadOnlyList<FileChange> WithIndex(
        ScrivenerProject project, IReadOnlyList<FileChange> changes, ScrivxContent before, ScrivxContent after)
    {
        if (ReadOrNull(FullPath(project, SearchIndex.Path)) is not { } index
            || SearchIndex.Update(index, changes, before, after, Read) is not { } updated
            || index.AsSpan().SequenceEqual(updated))
        {
            return changes;
        }

        return [new FileChange(SearchIndex.Path, index, updated), .. changes];

        byte[]? Read(string path) => changes.FirstOrDefault(c => c.Path == path) is { } change ? change.After : ReadOrNull(FullPath(project, path));
    }

    /// <summary>Changes in this project, from the oldest.</summary>
    public IReadOnlyList<ChangeEntry> History(ScrivenerProject project) =>
        [.. OpenStore(project).Journal.Read().Where(e => ProjectAccess.SamePath(e.Project, project.DirectoryPath))];

    /// <summary>Markdown from the last page write that has not been undone; <c>null</c> when the server did not create the page.</summary>
    internal string? LastPageContent(ScrivenerProject project, string id)
    {
        var store = OpenStore(project);
        return store.IsServerPage(WriteOperation.UpdatePage, id)
            ? Effective(store.Journal.Read())
                .LastOrDefault(e => e.DocumentId == id && e.Operation is WriteOperation.CreatePage or WriteOperation.UpdatePage)?.After
            : null;
    }

    /// <summary>State after the document's last exchange with the wiki; <c>null</c> when the journal does not know it.</summary>
    public WikiState? LastExchange(ScrivenerProject project, string id) =>
        Effective(History(project)).LastOrDefault(e => e.DocumentId == id && e.Wiki is not null)?.Wiki;

    /// <summary>Changes still in effect: without undos and without undone ones.</summary>
    private static IEnumerable<ChangeEntry> Effective(IReadOnlyList<ChangeEntry> entries)
    {
        var undone = entries.Select(e => e.Undoes).OfType<string>().ToHashSet();
        return entries.Where(e => e.Undoes is null && !undone.Contains(e.Id));
    }

    private ChangeEntry Commit(ScrivenerProject project, ChangeStore store, IReadOnlyList<FileChange> changes, ChangeEntry entry)
    {
        var missingBefore = MissingDirectories(project);
        store.SaveBackup(entry, changes, Path.GetFileName(project.ScrivxPath), SharedFile.ReadAllBytes(project.ScrivxPath));
        try
        {
            // Final check right before writing: the plan was made a moment earlier.
            policy.DemandWritable(project.DirectoryPath);
            foreach (var change in changes)
            {
                if (Hash(ReadOrNull(FullPath(project, change.Path))) != Hash(change.Before))
                {
                    throw new ScrivenerException($"The file {change.Path} changed during the operation. Nothing was written.");
                }
            }
        }
        catch
        {
            store.Discard(entry);
            throw;
        }

        try
        {
            foreach (var directory in entry.CreatedDirectories)
            {
                Directory.CreateDirectory(FullPath(project, directory));
            }

            foreach (var change in changes)
            {
                Set(FullPath(project, change.Path), change.After);
            }

            foreach (var directory in entry.RemovedDirectories.Select(d => FullPath(project, d)).Where(Directory.Exists))
            {
                Directory.Delete(directory);
            }

            Validate(project, changes, missingBefore);
            store.Journal.Append(entry);
        }
        catch (Exception e)
        {
            Restore(project, store, entry, e);
            throw new ScrivenerException($"The write failed and was rolled back: {e.Message}", e);
        }

        store.Complete(entry);
        return entry;
    }

    private void Restore(ScrivenerProject project, ChangeStore store, ChangeEntry entry, Exception? cause)
    {
        try
        {
            foreach (var directory in entry.RemovedDirectories)
            {
                Directory.CreateDirectory(FullPath(project, directory));
            }

            foreach (var file in entry.Files.Reverse())
            {
                Set(FullPath(project, file.Path), store.ReadBackup(entry, file));
            }

            foreach (var directory in entry.CreatedDirectories.Select(d => FullPath(project, d)).Where(Directory.Exists))
            {
                Directory.Delete(directory);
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
    private void RecoverInterrupted(ScrivenerProject project, ChangeStore store)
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
                var hash = Hash(ReadOrNull(FullPath(project, file.Path)));
                if (hash != file.Before && hash != file.After)
                {
                    throw new ScrivenerException(
                        $"The previous write was interrupted, and the file {file.Path} has changed since then. The server cannot tell which version is right. " +
                        $"Compare it with the backup in {store.BackupPath(entry.Backup)}, then delete the file {PendingFile} there.");
                }
            }

            Restore(project, store, entry, cause: null);
        }
    }

    private void Validate(ScrivenerProject project, IReadOnlyList<FileChange> changes, HashSet<string> missingBefore)
    {
        foreach (var change in changes)
        {
            var content = ReadOrNull(FullPath(project, change.Path));
            if (Hash(content) != Hash(change.After))
            {
                throw new ScrivenerException($"After the write, the file {change.Path} does not have the content it should.");
            }

            if (content is not null && change.Path.EndsWith(".rtf", StringComparison.Ordinal))
            {
                RtfDocument.Parse(content);
            }
        }

        var written = ScrivxParser.Parse(SharedFile.ReadAllBytes(project.ScrivxPath));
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
        [.. ScrivxParser.Parse(SharedFile.ReadAllBytes(project.ScrivxPath)).Items.Select(i => i.Id)
            .Where(id => !Directory.Exists(FullPath(project, $"Files/Data/{id}")))];

    private void Set(string path, byte[]? content)
    {
        if (content is not null)
        {
            // A new article may go to a new wiki folder. After an undo the empty folder stays.
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            files.Write(path, content);
        }
        else if (File.Exists(path))
        {
            files.Delete(path);
        }
    }

    private static ChangeEntry NewEntry(ScrivenerProject project, ChangeRequest request, IReadOnlyList<FileChange> changes)
    {
        var id = Guid.NewGuid().ToString("N")[..8];
        var time = DateTimeOffset.Now;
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
            Files = [.. changes.Select(c => new ChangedFile(c.Path, Hash(c.Before), Hash(c.After)))],
        };
    }

    private ChangeStore OpenStore(ScrivenerProject project)
    {
        var root = Path.GetFullPath(string.IsNullOrWhiteSpace(options.BackupDirectory) ? DefaultBackupDirectory : options.BackupDirectory);
        // In the wiki, backups of articles would show up as articles.
        return PathGuard.IsInside(root, project.DirectoryPath)
            || (!string.IsNullOrWhiteSpace(options.WikiRoot) && PathGuard.IsInside(root, Path.GetFullPath(options.WikiRoot)))
            ? throw new ScrivenerException("BackupDirectory lies inside the project or the wiki. Set a directory outside them.")
            : new ChangeStore(root, project.Name, project.Identifier);
    }

    private string FullPath(ScrivenerProject project, string relative)
    {
        if (!relative.StartsWith(WikiPaths.Prefix, StringComparison.Ordinal))
        {
            return Path.Combine([project.DirectoryPath, .. relative.Split('/')]);
        }

        return string.IsNullOrWhiteSpace(options.WikiRoot)
            ? throw new ScrivenerException("This change concerns the wiki, but WikiRoot is not set.")
            : WikiPaths.Locate(options.WikiRoot, relative[WikiPaths.Prefix.Length..]);
    }

    private static byte[]? ReadOrNull(string path) => File.Exists(path) ? SharedFile.ReadAllBytes(path) : null;

    private static string? Hash(byte[]? content) => content is null ? null : Convert.ToHexStringLower(SHA256.HashData(content));

    /// <summary>Backups and the journal of one project: <c>BackupDirectory/project-identifier/</c>.</summary>
    private sealed class ChangeStore
    {
        private readonly string directory;

        public ChangeStore(string root, string projectName, string identifier)
        {
            // The identifier comes from a file, so before it becomes part of a path it must prove to be a GUID.
            var key = Guid.TryParseExact(identifier, "D", out var guid)
                ? guid.ToString("D")[..8]
                : throw new ScrivenerException("The project has no valid identifier, so writing is on hold.");
            // Renaming a project must not cut it off from its history.
            directory = (Directory.Exists(root) ? Directory.EnumerateDirectories(root, $"*-{key}").Order(StringComparer.Ordinal).FirstOrDefault() : null)
                ?? Path.Combine(root, $"{projectName}-{key}");
            Journal = new ChangeJournal(Path.Combine(directory, "changelog.jsonl"));
        }

        public ChangeJournal Journal { get; }

        public string BackupPath(string backup) => Path.Combine(directory, backup);

        /// <summary>Claude Desktop may start several server processes; only one writes at a time.</summary>
        public FileStream Lock()
        {
            Directory.CreateDirectory(directory);
            try
            {
                return new FileStream(Path.Combine(directory, ".lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException e)
            {
                throw new ScrivenerException("Another server process is writing to this project right now. Try again in a moment.", e);
            }
        }

        /// <summary>Pages are changed only by the one who created them; a pull also changes documents that an article was made from.</summary>
        public bool IsServerPage(WriteOperation operation, string id) => Effective(Journal.Read()).Any(e => e.DocumentId == id
            && (operation == WriteOperation.PullFromWiki
                ? e.Operation is WriteOperation.ImportFromWiki or WriteOperation.ExportToWiki
                : e.Operation == WriteOperation.CreatePage));

        public void SaveBackup(ChangeEntry entry, IReadOnlyList<FileChange> changes, string scrivxName, byte[] scrivx)
        {
            var target = BackupPath(entry.Backup);
            Directory.CreateDirectory(target);
            // .scrivx always goes to the backup, even when the change does not touch it.
            foreach (var (path, content) in changes.Where(c => c.Path != scrivxName).Select(c => (c.Path, c.Before)).Prepend((scrivxName, scrivx)))
            {
                if (content is not null)
                {
                    var file = InBackup(target, path);
                    Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                    WriteDurable(file, content);
                }
            }

            WriteDurable(Path.Combine(target, PendingFile), JsonSerializer.SerializeToUtf8Bytes(entry, ChangeJournal.Json));
        }

        public byte[]? ReadBackup(ChangeEntry entry, ChangedFile file)
        {
            if (file.Before is null)
            {
                return null;
            }

            var content = ReadOrNull(InBackup(BackupPath(entry.Backup), file.Path));
            return Hash(content) == file.Before
                ? content
                : throw new ScrivenerException($"The backup of {file.Path} in {BackupPath(entry.Backup)} is damaged or missing.");
        }

        public IReadOnlyList<ChangeEntry> Pending() => [.. Directory.EnumerateDirectories(directory)
            .Select(d => Path.Combine(d, PendingFile)).Where(File.Exists).Order(StringComparer.Ordinal)
            .Select(f => JsonSerializer.Deserialize<ChangeEntry>(File.ReadAllBytes(f), ChangeJournal.Json)).OfType<ChangeEntry>()];

        public void Complete(ChangeEntry entry) => File.Move(
            Path.Combine(BackupPath(entry.Backup), PendingFile), Path.Combine(BackupPath(entry.Backup), CompletedFile), overwrite: true);

        /// <summary>Deletes the backup of a change that is not in the project. The project is then byte for byte the same as in the backup.</summary>
        public void Discard(ChangeEntry entry) => Directory.Delete(BackupPath(entry.Backup), recursive: true);

        /// <summary>Wiki files are backed up in the <c>wiki</c> subdirectory, because a colon cannot be part of a name.</summary>
        private static string InBackup(string backup, string path) => Path.Combine(
            [backup, .. (path.StartsWith(WikiPaths.Prefix, StringComparison.Ordinal) ? $"wiki/{path[WikiPaths.Prefix.Length..]}" : path).Split('/')]);

        private static void WriteDurable(string path, byte[] content)
        {
            using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            stream.Write(content);
            stream.Flush(flushToDisk: true);
        }
    }
}

/// <summary>Changes prepared in memory. Nothing reaches the disk until the plan passes <see cref="WritePolicy"/>.</summary>
public sealed class ChangePlan
{
    private readonly Func<string, string> locate;
    private readonly Dictionary<string, byte[]?> original = [];
    private readonly Dictionary<string, byte[]?> planned = [];

    internal ChangePlan(Func<string, string> locate) => this.locate = locate;

    /// <summary>State of a file including the earlier changes in the plan.</summary>
    /// <param name="path">Path as in <see cref="FileChange"/>.</param>
    public byte[]? Read(string path)
    {
        if (planned.TryGetValue(path, out var content))
        {
            return content;
        }

        var full = locate(path);
        content = File.Exists(full) ? SharedFile.ReadAllBytes(full) : null;
        original[path] = content;
        planned[path] = content;
        return content;
    }

    /// <summary>Plans new file content; <c>null</c> deletes the file.</summary>
    public void Write(string path, byte[]? content)
    {
        Read(path);
        planned[path] = content;
    }

    internal byte[]? Original(string path) => original[path];

    /// <summary>Actual changes, with the <c>docs.checksum</c> update added. The .scrivx file comes last, because it points to the others.</summary>
    internal IReadOnlyList<FileChange> GetChanges()
    {
        var changes = Changed();
        if (changes.Any(c => c.Path.StartsWith("Files/Data/", StringComparison.Ordinal)) && Read(DocsChecksum.Path) is { } checksums)
        {
            Write(DocsChecksum.Path, DocsChecksum.Update(checksums, changes));
            changes = Changed();
        }

        return [.. changes.OrderBy(c => c.Path.EndsWith(".scrivx", StringComparison.OrdinalIgnoreCase))];

        List<FileChange> Changed() => [.. planned.Select(p => new FileChange(p.Key, original[p.Key], p.Value))
            .Where(c => !(c.Before is null ? c.After is null : c.After is not null && c.Before.AsSpan().SequenceEqual(c.After)))];
    }
}
