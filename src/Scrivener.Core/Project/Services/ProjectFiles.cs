using System.Collections.Concurrent;
using System.IO.Abstractions;
using System.Xml;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.IO.Abstractions;

namespace Scrivener.Core.Project.Services;

/// <summary>
/// The files of one open project as the server last read them. A file is read again only when its date or size has changed,
/// and a read that hits Scrivener in the middle of a save is repeated.
/// </summary>
public sealed class ProjectFiles
{
    private const int ReadAttempts = 5;

    private readonly ConcurrentDictionary<string, (FileStamp Stamp, object Value)> _cache = new();
    private readonly ISharedFileReader _files;
    private readonly IPause _pause;
    private readonly IFileSystem _fileSystem;

    private readonly record struct FileStamp(DateTime Modified, long Length);

    internal ProjectFiles(ISharedFileReader files, IPause pause, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(pause);
        ArgumentNullException.ThrowIfNull(fileSystem);

        _files = files;
        _pause = pause;
        _fileSystem = fileSystem;
    }

    /// <summary>The parsed content of a file; <c>null</c> when the file does not exist.</summary>
    /// <param name="path">Full path.</param>
    /// <param name="parse">Reads the content. Its result is kept until the file changes.</param>
    /// <param name="description">What the file is, for the message when it cannot be read.</param>
    public T? Read<T>(string path, Func<byte[], T> parse, string description)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(parse);

        var info = _fileSystem.FileInfo.New(path);
        if (!info.Exists)
        {
            return null;
        }

        var stamp = new FileStamp(info.LastWriteTimeUtc, info.Length);
        if (_cache.TryGetValue(path, out var hit) && hit.Stamp == stamp)
        {
            return (T)hit.Value;
        }

        var value = ReadWithRetry(path, parse, description);
        _cache[path] = (stamp, value);
        return value;
    }

    /// <summary>Scrivener saves every few seconds; a read during a save may hit an incomplete file.</summary>
    private T ReadWithRetry<T>(string path, Func<byte[], T> parse, string description)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return parse(_files.ReadAllBytes(path));
            }
            catch (Exception e) when (e is IOException or XmlException or InvalidDataException or UnauthorizedAccessException)
            {
                if (attempt == ReadAttempts)
                {
                    throw new ScrivenerException($"Could not read: {description}. {e.Message}", e);
                }

                _pause.Wait(TimeSpan.FromMilliseconds(50 * attempt));
            }
        }
    }
}