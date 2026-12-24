using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Scrivener.Core.IO;

namespace Scrivener.Core.Writing;

/// <summary>A file covered by a change and the SHA-256 hashes of its states; <c>null</c> = the file did not exist.</summary>
public sealed record ChangedFile(string Path, string? Before, string? After);

/// <summary>State of both sides after an exchange with the wiki. Later changes are compared with it.</summary>
/// <param name="Path">Article path relative to the wiki directory.</param>
/// <param name="Article">Article without the <c>scrivener:</c> block.</param>
/// <param name="Body">Document content as Markdown.</param>
/// <param name="Synopsis">Document synopsis.</param>
/// <param name="Keywords">Document keywords.</param>
/// <param name="Title">Document title.</param>
public sealed record WikiState(string Path, string Article, string Body, string Synopsis, IReadOnlyList<string> Keywords, string? Title = null);

/// <summary>One entry in the change journal.</summary>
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

    /// <summary>Full path of the project. A copy of a project has the same identifier but its own undo history.</summary>
    public required string Project { get; init; }

    /// <summary>Name of the subdirectory with copies of the files from before the change.</summary>
    public required string Backup { get; init; }

    public required IReadOnlyList<ChangedFile> Files { get; init; }

    public IReadOnlyList<string> CreatedDirectories { get; init; } = [];

    public IReadOnlyList<string> RemovedDirectories { get; init; } = [];

    public WikiState? Wiki { get; init; }

    /// <summary>ID of the undone change, if this entry is an undo.</summary>
    public string? Undoes { get; init; }
}

/// <summary>Append-only change journal in the JSON Lines format.</summary>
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
            // A truncated last line (power loss) must not stick to the new entry.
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
                // A truncated line: the change itself has a backup in its directory, and the rest of the journal is readable.
            }
        }

        return entries;
    }
}
