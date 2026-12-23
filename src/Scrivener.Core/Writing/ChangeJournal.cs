using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Scrivener.Core.IO;

namespace Scrivener.Core.Writing;

/// <summary>Plik objęty zmianą i skróty SHA-256 jego stanów; <c>null</c> = pliku nie było.</summary>
public sealed record ChangedFile(string Path, string? Before, string? After);

/// <summary>Stan obu stron po wymianie z wiki. Do niego porównuje się późniejsze zmiany.</summary>
/// <param name="Path">Ścieżka artykułu względem katalogu wiki.</param>
/// <param name="Article">Artykuł bez bloku <c>scrivener:</c>.</param>
/// <param name="Body">Treść dokumentu jako Markdown.</param>
/// <param name="Synopsis">Synopsa dokumentu.</param>
/// <param name="Keywords">Keywordy dokumentu.</param>
/// <param name="Title">Tytuł dokumentu.</param>
public sealed record WikiState(string Path, string Article, string Body, string Synopsis, IReadOnlyList<string> Keywords, string? Title = null);

/// <summary>Jeden zapis w dzienniku zmian.</summary>
public sealed record ChangeEntry
{
    public required string Id { get; init; }

    public required DateTimeOffset Time { get; init; }

    public required string Tool { get; init; }

    public required WriteOperation Operation { get; init; }

    public required string DocumentId { get; init; }

    public required string Document { get; init; }

    public required string Field { get; init; }

    public string? Before { get; init; }

    public string? After { get; init; }

    /// <summary>Pełna ścieżka projektu. Kopia projektu ma ten sam identyfikator, ale własną historię cofania.</summary>
    public required string Project { get; init; }

    /// <summary>Nazwa podkatalogu z kopią plików sprzed zmiany.</summary>
    public required string Backup { get; init; }

    public required IReadOnlyList<ChangedFile> Files { get; init; }

    public IReadOnlyList<string> CreatedDirectories { get; init; } = [];

    public IReadOnlyList<string> RemovedDirectories { get; init; } = [];

    public WikiState? Wiki { get; init; }

    /// <summary>ID cofniętej zmiany, jeśli ten wpis jest cofnięciem.</summary>
    public string? Undoes { get; init; }
}

/// <summary>Dziennik zmian w formacie JSON Lines, tylko do dopisywania.</summary>
internal sealed class ChangeJournal(string path)
{
    public static readonly JsonSerializerOptions Json = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    public void Append(ChangeEntry entry)
    {
        using var stream = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);
        var prefix = "";
        if (stream.Length > 0)
        {
            // Urwany ostatni wiersz (zanik zasilania) nie może skleić się z nowym wpisem.
            stream.Seek(-1, SeekOrigin.End);
            prefix = stream.ReadByte() == '\n' ? "" : "\n";
        }

        stream.Write(Encoding.UTF8.GetBytes(prefix + JsonSerializer.Serialize(entry, Json) + "\n"));
        stream.Flush(flushToDisk: true);
    }

    public IReadOnlyList<ChangeEntry> Read()
    {
        if (!File.Exists(path))
        {
            return [];
        }

        var entries = new List<ChangeEntry>();
        foreach (var line in Encoding.UTF8.GetString(SharedFile.ReadAllBytes(path)).Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                if (JsonSerializer.Deserialize<ChangeEntry>(line, Json) is { } entry)
                {
                    entries.Add(entry);
                }
            }
            catch (JsonException)
            {
                // Urwany wiersz: sama zmiana ma kopię w swoim katalogu, a reszta dziennika jest czytelna.
            }
        }

        return entries;
    }
}
