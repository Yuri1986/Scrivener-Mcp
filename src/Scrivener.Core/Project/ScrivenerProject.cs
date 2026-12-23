using System.Collections.Concurrent;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Scrivener.Core.IO;
using Scrivener.Core.Model;
using Scrivener.Core.Rtf;
using Scrivener.Core.Text;

namespace Scrivener.Core.Project;

/// <summary>
/// Projekt <c>.scriv</c> tylko do odczytu. Stan bindera i treść dokumentów odświeżają się same,
/// gdy zmieni się czas modyfikacji lub rozmiar pliku.
/// </summary>
public sealed class ScrivenerProject
{
    private const int ReadAttempts = 5;

    private readonly Lock gate = new();
    private readonly ConcurrentDictionary<string, (FileStamp Stamp, object Value)> cache = new();
        private (FileStamp Stamp, Snapshot Value)? current;

    private readonly record struct FileStamp(DateTime Modified, long Length);

    private sealed record Snapshot(ScrivxContent Content, ILookup<string, BinderItem> ById);

    private ScrivenerProject(string directory, string scrivxPath)
    {
        DirectoryPath = directory;
        ScrivxPath = scrivxPath;
    }

    public string DirectoryPath { get; }

    public string ScrivxPath { get; }

    /// <summary>Stały identyfikator projektu nadany przez Scrivenera. Kopia projektu ma ten sam.</summary>
    public string Identifier => Load().Content.Identifier;

    public string Name => Path.GetFileNameWithoutExtension(DirectoryPath);

    public IReadOnlyList<BinderItem> Roots => Load().Content.Roots;

    public ProjectDefinitions Definitions => Load().Content.Definitions;

    public static ScrivenerProject Open(string directory)
    {
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        if (!Directory.Exists(full))
        {
            throw new ScrivenerException($"Nie ma takiego projektu: {full}");
        }

        var expected = Path.Combine(full, Path.GetFileNameWithoutExtension(full) + ".scrivx");
        var candidates = File.Exists(expected) ? [expected] : Directory.GetFiles(full, "*.scrivx");
        if (candidates.Length != 1)
        {
            throw new ScrivenerException($"W folderze {full} oczekiwano jednego pliku .scrivx, a jest {candidates.Length}.");
        }

        var project = new ScrivenerProject(full, candidates[0]);
        project.Load();
        return project;
    }

    /// <summary>Wszystkie elementy w kolejności bindera; kosz tylko na życzenie.</summary>
    public IEnumerable<BinderItem> Items(bool includeTrash = false) =>
        Roots.SelectMany(r => r.SelfAndDescendants()).Where(i => includeTrash || !i.IsInTrash);

    /// <summary>Znajduje element po UUID, pełnej ścieżce bindera albo tytule. Niejednoznaczność to błąd z listą kandydatów.</summary>
    public BinderItem Find(string reference)
    {
        var key = reference.Trim().Trim('/').Normalize(NormalizationForm.FormC);
        if (key.Length == 0)
        {
            throw new ScrivenerException("Podaj UUID, tytuł albo ścieżkę dokumentu.");
        }

        var snapshot = Load();
        var all = snapshot.Content.Items.ToList();
        List<BinderItem> matches = [.. snapshot.ById[key]];
        if (matches.Count == 0)
        {
            matches = all.FindAll(i => Same(i.Path));
        }

        if (matches.Count == 0)
        {
            matches = all.FindAll(i => Same(i.Title));
            if (matches.Exists(i => !i.IsInTrash))
            {
                matches.RemoveAll(i => i.IsInTrash);
            }
        }

        return matches.Count switch
        {
            1 => matches[0],
            0 => throw new ScrivenerException($"Nie znaleziono dokumentu „{reference}”. Użyj get_binder, żeby zobaczyć tytuły i UUID."),
            _ => throw new ScrivenerException(
                $"„{reference}” pasuje do {matches.Count} elementów. Podaj UUID:\n" +
                string.Join('\n', matches.Take(20).Select(m => $"- {m.Id}  {m.Path}"))),
        };

        bool Same(string value) => string.Equals(value.Normalize(NormalizationForm.FormC), key, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Style projektu; pusty zestaw, gdy pliku nie ma.</summary>
    public StyleSheet Styles =>
        Cached(Path.Combine(DirectoryPath, "Files", "styles.xml"), StyleSheet.Parse, "styles.xml") ?? StyleSheet.Empty;

    public RtfDocument ReadContent(BinderItem item) => Cached(item, "content.rtf", b =>
    {
        // Numery stylów w treści mają sens tylko razem z content.styles, które Scrivener zapisuje z nią.
        var ids = Cached(item, "content.styles", StyleSheet.ParseIds) ?? [];
        return RtfDocument.Parse(b, n => n < ids.Length && Styles.IsBlockQuote(ids[n]));
    }) ?? RtfDocument.Empty;

    public RtfDocument ReadNotes(BinderItem item) => Cached(item, "notes.rtf", b => RtfDocument.Parse(b)) ?? RtfDocument.Empty;

    public string ReadSynopsis(BinderItem item) =>
        (Cached(item, "synopsis.txt", b => Encoding.UTF8.GetString(b).TrimStart('\uFEFF').ReplaceLineEndings("\n")) ?? "").Trim();

    public IReadOnlyDictionary<string, DocumentComment> ReadComments(BinderItem item) =>
        Cached(item, "content.comments", ParseComments) ?? [];

    public int CountWords(BinderItem item) => TextTools.CountWords(ReadContent(item).PlainText);

    private static Dictionary<string, DocumentComment> ParseComments(byte[] xml)
    {
        using var stream = new MemoryStream(xml);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        var result = new Dictionary<string, DocumentComment>();
        foreach (var comment in XDocument.Load(reader).Root?.Elements("Comment") ?? [])
        {
            var id = (string?)comment.Attribute("ID") ?? "";
            var text = RtfDocument.Parse(Encoding.Latin1.GetBytes(comment.Value.TrimStart())).PlainText;
            result[id] = new DocumentComment(id, (string?)comment.Attribute("Footnote") == "Yes", text);
        }

        return result;
    }

    private T? Cached<T>(BinderItem item, string fileName, Func<byte[], T> parse)
        where T : class
    {
        // UUID pochodzi z pliku i staje się nazwą katalogu, więc musi być prawdziwym GUID-em.
        if (!Guid.TryParseExact(item.Id, "D", out _))
        {
            return null;
        }

        return Cached(Path.Combine(DirectoryPath, "Files", "Data", item.Id, fileName), parse, $"{fileName} dokumentu „{item.Title}”");
    }

    private T? Cached<T>(string path, Func<byte[], T> parse, string description)
        where T : class
    {
        if (Stamp(path) is not { } stamp)
        {
            return null;
        }

        if (cache.TryGetValue(path, out var hit) && hit.Stamp == stamp)
        {
            return (T)hit.Value;
        }

        var value = ReadWithRetry(path, parse, description);
        cache[path] = (stamp, value);
        return value;
    }

    private Snapshot Load()
    {
        lock (gate)
        {
            var stamp = Stamp(ScrivxPath) ?? throw new ScrivenerException($"Zniknął plik projektu: {ScrivxPath}");
            if (current is { } known && known.Stamp == stamp)
            {
                return known.Value;
            }

            var content = ReadWithRetry(ScrivxPath, ScrivxParser.Parse, "plik .scrivx");
            var byId = content.Items.ToLookup(i => i.Id, StringComparer.OrdinalIgnoreCase);
            var snapshot = new Snapshot(content, byId);
            current = (stamp, snapshot);
            return snapshot;
        }
    }

    private static FileStamp? Stamp(string path)
    {
        var info = new FileInfo(path);
        return info.Exists ? new FileStamp(info.LastWriteTimeUtc, info.Length) : null;
    }

    /// <summary>Scrivener zapisuje co kilka sekund; odczyt w trakcie zapisu może trafić na niepełny plik.</summary>
    private static T ReadWithRetry<T>(string path, Func<byte[], T> parse, string description)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return parse(SharedFile.ReadAllBytes(path));
            }
            catch (Exception e) when (e is IOException or XmlException or InvalidDataException or UnauthorizedAccessException)
            {
                if (attempt == ReadAttempts)
                {
                    throw new ScrivenerException($"Nie udało się odczytać: {description}. {e.Message}", e);
                }

                Thread.Sleep(50 * attempt);
            }
        }
    }
}
