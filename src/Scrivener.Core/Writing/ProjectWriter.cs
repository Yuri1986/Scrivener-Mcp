using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Scrivener.Core.Configuration;
using Scrivener.Core.IO;
using Scrivener.Core.Project;
using Scrivener.Core.Rtf;

namespace Scrivener.Core.Writing;

/// <summary>Opis zmiany do dziennika.</summary>
public sealed record ChangeRequest(
    string Tool, WriteOperation Operation, string DocumentId, string Document, string Field, string? Before, string? After, WikiState? Wiki = null);

/// <summary>
/// Jedyna droga zapisu do projektu i do wiki. Kolejność: warunki → plan w pamięci → <see cref="WritePolicy"/> → kopia → zapis →
/// walidacja → dziennik. Błąd po rozpoczęciu zapisu przywraca stan sprzed zmiany.
/// </summary>
public sealed class ProjectWriter(ServerOptions options, WritePolicy policy, IFileWriter files)
{
    private const string PendingFile = "pending.json";
    private const string CompletedFile = "change.json";

    public static string DefaultBackupDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ScrivenerMcp", "backups");

    /// <summary>Wykonuje zmianę. Zwraca <c>null</c>, gdy plan niczego nie zmienia.</summary>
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
        var after = ScrivxParser.Parse(changePlan.Read(scrivxName) ?? throw new ScrivenerException("Nie wolno usunąć pliku .scrivx."));
        var before = ScrivxParser.Parse(changePlan.Original(scrivxName)!);
        policy.Demand(request.Operation, request.DocumentId, scrivxName, changes, before, after, store.IsServerPage);

        // Indeks powstaje dopiero z zaakceptowanych zmian. Plan narzędzia, który sam go dotyka, polityka odrzuca.
        changes = WithIndex(project, changes, before, after);
        var known = before.Items.Select(i => i.Id).ToHashSet();
        List<string> directories = [.. after.Items.Where(i => !known.Contains(i.Id)).Select(i => $"Files/Data/{i.Id}")
            .Where(d => !Directory.Exists(FullPath(project, d)))];
        return Commit(project, store, changes, NewEntry(project, request, changes) with { CreatedDirectories = directories });
    }

    /// <summary>Przywraca stan sprzed ostatniej niecofniętej zmiany, o ile nikt od tego czasu nie zmienił tych plików.</summary>
    public ChangeEntry UndoLast(ScrivenerProject project)
    {
        policy.DemandWritable(project.DirectoryPath);
        var store = OpenStore(project);
        using var exclusive = store.Lock();
        RecoverInterrupted(project, store);

        var history = History(project);
        var undone = history.Select(e => e.Undoes).OfType<string>().ToHashSet();
        var last = history.LastOrDefault(e => e.Undoes is null && !undone.Contains(e.Id))
            ?? throw new ScrivenerException("Nie ma zmiany do cofnięcia w tym projekcie.");

        var changes = new List<FileChange>();
        // Scrivener przepisuje indeks przy każdym zamknięciu, więc jego zmiana nie może blokować cofnięcia.
        foreach (var file in last.Files.Where(f => f.Path != SearchIndex.Path))
        {
            var current = ReadOrNull(FullPath(project, file.Path));
            if (Hash(current) != file.After)
            {
                throw new ScrivenerException(
                    $"Nie cofnięto: plik {file.Path} zmienił się po tej zmianie, a cofnięcie skasowałoby nowszą wersję. " +
                    $"Kopia sprzed zmiany: {store.BackupPath(last.Backup)}");
            }

            changes.Add(new FileChange(file.Path, current, store.ReadBackup(last, file)));
        }

        foreach (var directory in last.CreatedDirectories.Select(d => FullPath(project, d)).Where(Directory.Exists))
        {
            var expected = last.Files.Select(f => FullPath(project, f.Path)).ToHashSet();
            if (Directory.EnumerateFileSystemEntries(directory).FirstOrDefault(f => !expected.Contains(f)) is { } extra)
            {
                throw new ScrivenerException($"Nie cofnięto: do nowego dokumentu dodano później plik {Path.GetFileName(extra)}.");
            }
        }

        // Cofnięcie to ta sama zmiana czytana od końca, więc obowiązuje ją ta sama polityka.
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

    /// <summary>Dodaje aktualizację <c>search.indexes</c> na początku, żeby .scrivx został ostatni.</summary>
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

    /// <summary>Zmiany w tym projekcie, od najstarszej.</summary>
    public IReadOnlyList<ChangeEntry> History(ScrivenerProject project) =>
        [.. OpenStore(project).Journal.Read().Where(e => ProjectAccess.SamePath(e.Project, project.DirectoryPath))];

    /// <summary>Markdown z ostatniego niecofniętego zapisu strony; <c>null</c>, gdy serwer jej nie utworzył.</summary>
    internal string? LastPageContent(ScrivenerProject project, string id)
    {
        var store = OpenStore(project);
        return store.IsServerPage(WriteOperation.UpdatePage, id)
            ? Effective(store.Journal.Read())
                .LastOrDefault(e => e.DocumentId == id && e.Operation is WriteOperation.CreatePage or WriteOperation.UpdatePage)?.After
            : null;
    }

    /// <summary>Stan po ostatniej wymianie dokumentu z wiki; <c>null</c>, gdy dziennik go nie zna.</summary>
    public WikiState? LastExchange(ScrivenerProject project, string id) =>
        Effective(History(project)).LastOrDefault(e => e.DocumentId == id && e.Wiki is not null)?.Wiki;

    /// <summary>Zmiany, które nadal obowiązują: bez cofnięć i bez cofniętych.</summary>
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
            // Ostatnie sprawdzenie tuż przed zapisem: plan powstał chwilę wcześniej.
            policy.DemandWritable(project.DirectoryPath);
            foreach (var change in changes)
            {
                if (Hash(ReadOrNull(FullPath(project, change.Path))) != Hash(change.Before))
                {
                    throw new ScrivenerException($"Plik {change.Path} zmienił się w trakcie operacji. Niczego nie zapisano.");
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
            throw new ScrivenerException($"Zapis się nie powiódł i został wycofany: {e.Message}", e);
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
                $"Zapis się nie powiódł ({cause?.Message ?? "przerwany proces"}), a automatyczne przywrócenie też nie ({e.Message}). " +
                $"Nie otwieraj projektu w Scrivenerze. Kopia plików sprzed zmiany: {store.BackupPath(entry.Backup)}", e);
        }
    }

    /// <summary>Kończy sprawę zmiany, w trakcie której serwer przestał działać: projekt wraca do stanu sprzed niej.</summary>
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
                        $"Poprzedni zapis został przerwany, a plik {file.Path} zmienił się od tego czasu. Serwer nie wie, która wersja jest właściwa. " +
                        $"Porównaj go z kopią w {store.BackupPath(entry.Backup)}, a potem usuń tam plik {PendingFile}.");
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
                throw new ScrivenerException($"Po zapisie plik {change.Path} ma inną treść, niż powinien.");
            }

            if (content is not null && change.Path.EndsWith(".rtf", StringComparison.Ordinal))
            {
                RtfDocument.Parse(content);
            }
        }

        var written = ScrivxParser.Parse(SharedFile.ReadAllBytes(project.ScrivxPath));
        if (written.Items.GroupBy(i => i.Id, StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1))
        {
            throw new ScrivenerException("Po zapisie w binderze powtarzają się UUID.");
        }

        if (MissingDirectories(project).Except(missingBefore).FirstOrDefault() is { } missing)
        {
            throw new ScrivenerException($"Po zapisie brakuje katalogu danych dokumentu {missing}.");
        }
    }

    /// <summary>Elementy bez katalogu danych. Foldery główne nigdy go nie mają, a klon gita gubi puste, więc liczy się tylko przyrost.</summary>
    private HashSet<string> MissingDirectories(ScrivenerProject project) =>
        [.. ScrivxParser.Parse(SharedFile.ReadAllBytes(project.ScrivxPath)).Items.Select(i => i.Id)
            .Where(id => !Directory.Exists(FullPath(project, $"Files/Data/{id}")))];

    private void Set(string path, byte[]? content)
    {
        if (content is not null)
        {
            // Nowy artykuł może trafić do nowego folderu wiki. Po cofnięciu pusty folder zostaje.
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
        // W wiki kopie artykułów pokazałyby się jako artykuły.
        return PathGuard.IsInside(root, project.DirectoryPath)
            || (!string.IsNullOrWhiteSpace(options.WikiRoot) && PathGuard.IsInside(root, Path.GetFullPath(options.WikiRoot)))
            ? throw new ScrivenerException("BackupDirectory leży wewnątrz projektu albo wiki. Ustaw katalog poza nimi.")
            : new ChangeStore(root, project.Name, project.Identifier);
    }

    private string FullPath(ScrivenerProject project, string relative)
    {
        if (!relative.StartsWith(WikiPaths.Prefix, StringComparison.Ordinal))
        {
            return Path.Combine([project.DirectoryPath, .. relative.Split('/')]);
        }

        return string.IsNullOrWhiteSpace(options.WikiRoot)
            ? throw new ScrivenerException("Ta zmiana dotyczy wiki, a WikiRoot nie jest ustawiony.")
            : WikiPaths.Locate(options.WikiRoot, relative[WikiPaths.Prefix.Length..]);
    }

    private static byte[]? ReadOrNull(string path) => File.Exists(path) ? SharedFile.ReadAllBytes(path) : null;

    private static string? Hash(byte[]? content) => content is null ? null : Convert.ToHexStringLower(SHA256.HashData(content));

    /// <summary>Kopie i dziennik jednego projektu: <c>BackupDirectory/projekt-identyfikator/</c>.</summary>
    private sealed class ChangeStore
    {
        private readonly string directory;

        public ChangeStore(string root, string projectName, string identifier)
        {
            // Identyfikator pochodzi z pliku, więc zanim stanie się częścią ścieżki, musi być GUID-em.
            var key = Guid.TryParseExact(identifier, "D", out var guid)
                ? guid.ToString("D")[..8]
                : throw new ScrivenerException("Projekt nie ma poprawnego identyfikatora, więc zapis jest wstrzymany.");
            // Zmiana nazwy projektu nie może odciąć go od historii.
            directory = (Directory.Exists(root) ? Directory.EnumerateDirectories(root, $"*-{key}").Order(StringComparer.Ordinal).FirstOrDefault() : null)
                ?? Path.Combine(root, $"{projectName}-{key}");
            Journal = new ChangeJournal(Path.Combine(directory, "changelog.jsonl"));
        }

        public ChangeJournal Journal { get; }

        public string BackupPath(string backup) => Path.Combine(directory, backup);

        /// <summary>Claude Desktop potrafi uruchomić kilka procesów serwera; zapisuje tylko jeden naraz.</summary>
        public FileStream Lock()
        {
            Directory.CreateDirectory(directory);
            try
            {
                return new FileStream(Path.Combine(directory, ".lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException e)
            {
                throw new ScrivenerException("Inny proces serwera właśnie zapisuje w tym projekcie. Spróbuj ponownie za chwilę.", e);
            }
        }

        /// <summary>Strony zmienia tylko ten, kto je utworzył, a pull także dokumenty, z których powstał artykuł.</summary>
        public bool IsServerPage(WriteOperation operation, string id) => Effective(Journal.Read()).Any(e => e.DocumentId == id
            && (operation == WriteOperation.PullFromWiki
                ? e.Operation is WriteOperation.ImportFromWiki or WriteOperation.ExportToWiki
                : e.Operation == WriteOperation.CreatePage));

        public void SaveBackup(ChangeEntry entry, IReadOnlyList<FileChange> changes, string scrivxName, byte[] scrivx)
        {
            var target = BackupPath(entry.Backup);
            Directory.CreateDirectory(target);
            // .scrivx zawsze trafia do kopii, także gdy zmiana go nie dotyczy.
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
                : throw new ScrivenerException($"Kopia pliku {file.Path} w {BackupPath(entry.Backup)} jest uszkodzona albo jej brakuje.");
        }

        public IReadOnlyList<ChangeEntry> Pending() => [.. Directory.EnumerateDirectories(directory)
            .Select(d => Path.Combine(d, PendingFile)).Where(File.Exists).Order(StringComparer.Ordinal)
            .Select(f => JsonSerializer.Deserialize<ChangeEntry>(File.ReadAllBytes(f), ChangeJournal.Json)).OfType<ChangeEntry>()];

        public void Complete(ChangeEntry entry) => File.Move(
            Path.Combine(BackupPath(entry.Backup), PendingFile), Path.Combine(BackupPath(entry.Backup), CompletedFile), overwrite: true);

        /// <summary>Usuwa kopię zmiany, której w projekcie nie ma. Projekt jest wtedy bajt w bajt taki jak w kopii.</summary>
        public void Discard(ChangeEntry entry) => Directory.Delete(BackupPath(entry.Backup), recursive: true);

        /// <summary>Pliki wiki leżą w kopii w podkatalogu <c>wiki</c>, bo dwukropek nie może być częścią nazwy.</summary>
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

/// <summary>Zmiany przygotowane w pamięci. Nic nie trafia na dysk, dopóki plan nie przejdzie przez <see cref="WritePolicy"/>.</summary>
public sealed class ChangePlan
{
    private readonly Func<string, string> locate;
    private readonly Dictionary<string, byte[]?> original = [];
    private readonly Dictionary<string, byte[]?> planned = [];

    internal ChangePlan(Func<string, string> locate) => this.locate = locate;

    /// <summary>Stan pliku z uwzględnieniem wcześniejszych zmian w planie.</summary>
    /// <param name="path">Ścieżka jak w <see cref="FileChange"/>.</param>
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

    /// <summary>Planuje nową treść pliku; <c>null</c> usuwa plik.</summary>
    public void Write(string path, byte[]? content)
    {
        Read(path);
        planned[path] = content;
    }

    internal byte[]? Original(string path) => original[path];

    /// <summary>Faktyczne zmiany, z dopisaną aktualizacją <c>docs.checksum</c>. Plik .scrivx jest ostatni, bo wskazuje na pozostałe.</summary>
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
