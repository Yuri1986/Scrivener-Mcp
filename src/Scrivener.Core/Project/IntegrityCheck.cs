using System.Text;
using Scrivener.Core.IO;
using Scrivener.Core.Model;
using Scrivener.Core.Rtf;
using Scrivener.Core.Text;
using Scrivener.Core.Writing;

namespace Scrivener.Core.Project;

public enum ProblemSeverity
{
    /// <summary>Coś brakuje albo jest nieczytelne.</summary>
    Error,

    /// <summary>Niezgodność, która nie musi oznaczać utraty danych.</summary>
    Warning,
}

public sealed record IntegrityProblem(ProblemSeverity Severity, string Message);

/// <summary>Skan spójności projektu. Niczego nie zmienia i nie naprawia.</summary>
public static class IntegrityCheck
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, throwOnInvalidBytes: true);

    public static IReadOnlyList<IntegrityProblem> Run(ScrivenerProject project)
    {
        var problems = new List<IntegrityProblem>();
        var items = project.Items(includeTrash: true).ToList();
        var known = items.Select(i => i.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var data = Path.Combine(project.DirectoryPath, "Files", "Data");
        var checksums = ReadChecksums(data, problems);

        CheckBinder(items, problems);
        TryRead(() => project.Styles, problems);
        foreach (var item in items.Where(i => ScrivenerProject.IsUuid(i.Id)).DistinctBy(i => i.Id, StringComparer.OrdinalIgnoreCase))
        {
            CheckDocument(project, item, data, problems);
        }

        CheckChecksums(items, data, checksums, problems);
        CheckOrphans(data, known, problems);
        CheckSnapshots(project, known, problems);
        return [.. problems.OrderBy(p => p.Severity)];
    }

    private static void CheckBinder(List<BinderItem> items, List<IntegrityProblem> problems)
    {
        foreach (var item in items.Where(i => !ScrivenerProject.IsUuid(i.Id)))
        {
            Error(problems, item.Id.Length == 0
                ? $"Element „{item.Path}” nie ma UUID."
                : $"Element „{item.Path}” ma nieprawidłowy UUID: „{item.Id}”.");
        }

        foreach (var group in items.Where(i => i.Id.Length > 0).GroupBy(i => i.Id, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
        {
            Error(problems, $"UUID {group.Key} mają {group.Count()} elementy bindera, więc dzielą jedną treść: " +
                string.Join(", ", group.Select(i => $"„{i.Path}”")) + ".");
        }

        // Od typu folderu zależy ochrona manuskryptu.
        var drafts = items.Count(i => i.Type == BinderItemTypes.Draft);
        if (drafts != 1)
        {
            Error(problems, $"Projekt powinien mieć jeden folder manuskryptu (DraftFolder), a ma {drafts}.");
        }
    }

    private static void CheckDocument(ScrivenerProject project, BinderItem item, string data, List<IntegrityProblem> problems)
    {
        var directory = Path.Combine(data, item.Id);
        if (!Directory.Exists(directory))
        {
            // Foldery główne nie mają katalogu danych.
            if (item.Parent is not null)
            {
                Warning(problems, $"{Name(item)} nie ma katalogu danych. Pusty dokument powinien mieć pusty katalog; gubi je git i część programów do kopii.");
            }

            return;
        }

        TryRead(() => project.ReadContent(item), problems);
        TryRead(() => project.ReadComments(item), problems);
        TryRead(() => project.ReadNotes(item), problems);
        var synopsis = Path.Combine(directory, "synopsis.txt");
        if (File.Exists(synopsis))
        {
            try
            {
                StrictUtf8.GetString(SharedFile.ReadAllBytes(synopsis));
            }
            catch (Exception e) when (e is DecoderFallbackException or IOException or UnauthorizedAccessException)
            {
                Error(problems, $"{Name(item)}: synopsa jest nieczytelna. {e.Message}");
            }
        }
    }

    /// <summary>Plik docs.checksum to jedyny ślad po plikach, które powinny istnieć, a ich nie ma.</summary>
    private static void CheckChecksums(
        List<BinderItem> items, string data, SortedDictionary<string, string> checksums, List<IntegrityProblem> problems)
    {
        var byId = items.ToLookup(i => i.Id, StringComparer.OrdinalIgnoreCase);
        foreach (var (key, expected) in checksums)
        {
            var parts = key.Split('/');
            if (parts.Length != 2 || !ScrivenerProject.IsUuid(parts[0]) || Path.GetFileName(parts[1]) != parts[1])
            {
                Warning(problems, $"Nieznany wpis w docs.checksum: {key}.");
                continue;
            }

            // Pliki elementów spoza bindera opisuje kontrola katalogów.
            if (byId[parts[0]].FirstOrDefault() is not { } item)
            {
                continue;
            }

            var path = Path.Combine(data, parts[0], parts[1]);
            try
            {
                if (!File.Exists(path))
                {
                    Error(problems, $"{Name(item)}: brakuje pliku {parts[1]}, choć Scrivener go zapisał.");
                }
                else if (!string.Equals(DocsChecksum.Sha1(SharedFile.ReadAllBytes(path)), expected, StringComparison.OrdinalIgnoreCase))
                {
                    Warning(problems, $"{Name(item)}: plik {parts[1]} ma inną sumę kontrolną niż w docs.checksum. Zmienił go inny program albo synchronizacja.");
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Error(problems, $"{Name(item)}: nie udało się odczytać pliku {parts[1]}. {e.Message}");
            }
        }
    }

    private static SortedDictionary<string, string> ReadChecksums(string data, List<IntegrityProblem> problems)
    {
        var path = Path.Combine(data, "docs.checksum");
        try
        {
            if (File.Exists(path) && DocsChecksum.Parse(SharedFile.ReadAllBytes(path)) is { } entries)
            {
                return entries;
            }

            Warning(problems, "Brak czytelnego pliku docs.checksum, więc nie wiadomo, czy nie zginęły pliki dokumentów.");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Warning(problems, $"Nie udało się odczytać docs.checksum. {e.Message}");
        }

        return [];
    }

    private static void CheckOrphans(string data, HashSet<string> known, List<IntegrityProblem> problems)
    {
        if (!Directory.Exists(data))
        {
            Error(problems, "Brakuje katalogu Files/Data z treścią dokumentów.");
            return;
        }

        foreach (var directory in Directory.EnumerateDirectories(data).Order(StringComparer.OrdinalIgnoreCase))
        {
            var name = Path.GetFileName(directory);
            if (known.Contains(name))
            {
                continue;
            }

            var files = Directory.EnumerateFiles(directory).Select(f => Path.GetFileName(f)).Order(StringComparer.Ordinal).ToList();
            Warning(problems, $"Osierocony katalog Files/Data/{name}: w binderze nie ma takiego elementu. " +
                (files.Count == 0 ? "Jest pusty." : $"Pliki: {string.Join(", ", files)}.") + Beginning(Path.Combine(directory, "content.rtf")));
        }
    }

    /// <summary>Początek osieroconego tekstu, żeby autor rozpoznał, co to było.</summary>
    private static string Beginning(string path)
    {
        try
        {
            if (File.Exists(path) && RtfDocument.Parse(SharedFile.ReadAllBytes(path)).PlainText is { Length: > 0 } text)
            {
                var start = TextTools.Sentences(text).First();
                return $" Treść ({TextTools.CountWords(text)} słów) zaczyna się od: „{(start.Length > 120 ? start[..120] + "…" : start)}”";
            }

            return "";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return " Treść jest nieczytelna.";
        }
    }

    private static void CheckSnapshots(ScrivenerProject project, HashSet<string> known, List<IntegrityProblem> problems)
    {
        foreach (var id in project.SnapshotDocumentIds())
        {
            TryRead(() =>
            {
                var snapshots = project.Snapshots(id);
                if (!known.Contains(id))
                {
                    Warning(problems, $"Osierocone snapshoty ({snapshots.Count}) dokumentu {id}, którego nie ma w binderze.");
                }

                foreach (var snapshot in snapshots)
                {
                    if (snapshot.Title is null)
                    {
                        Warning(problems, $"Snapshot {snapshot.Id} nie ma wpisu w index.xml, więc Scrivener może go nie pokazywać.");
                    }

                    TryRead(() => project.ReadSnapshot(snapshot), problems);
                }

                return snapshots;
            }, problems);
        }
    }

    private static void TryRead(Func<object> read, List<IntegrityProblem> problems)
    {
        try
        {
            read();
        }
        catch (Exception e) when (e is ScrivenerException or IOException or UnauthorizedAccessException)
        {
            // Nieczytelny plik bywa potrzebny kilku dokumentom, np. styles.xml; zgłaszamy go raz.
            if (!problems.Exists(p => p.Message == e.Message))
            {
                Error(problems, e.Message);
            }
        }
    }

    private static string Name(BinderItem item) => $"„{item.Path}” ({item.Id})";

    private static void Error(List<IntegrityProblem> problems, string message) => problems.Add(new(ProblemSeverity.Error, message));

    private static void Warning(List<IntegrityProblem> problems, string message) => problems.Add(new(ProblemSeverity.Warning, message));
}
