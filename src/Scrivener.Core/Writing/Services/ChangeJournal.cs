using System.IO.Abstractions;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.Writing.Models;


namespace Scrivener.Core.Writing.Services;

/// <summary>Append-only change journal in the JSON Lines format.</summary>
internal sealed class ChangeJournal
{
    private readonly string _path;
    private readonly ISharedFileReader _files;

    private readonly IFileSystem _fileSystem;

    public ChangeJournal(string path, ISharedFileReader files, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(fileSystem);

        _fileSystem = fileSystem;
        _path = path;
        _files = files;
    }

    public static readonly JsonSerializerOptions Json = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    public void Append(ChangeEntry entry)
    {
        using var stream = new FileStream(_path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);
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
        if (!_fileSystem.File.Exists(_path))
        {
            return [];
        }

        var entries = new List<ChangeEntry>();
        foreach (var line in Encoding.UTF8.GetString(_files.ReadAllBytes(_path)).Split('\n', StringSplitOptions.RemoveEmptyEntries))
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