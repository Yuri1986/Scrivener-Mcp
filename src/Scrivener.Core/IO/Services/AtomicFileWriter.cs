using System.IO.Abstractions;

using Scrivener.Core.IO.Abstractions;

namespace Scrivener.Core.IO.Services;

/// <summary>
/// Writes through a temporary file in the same directory and a swap, so a reader never sees half a file.
/// Waits out short locks taken by OneDrive or an antivirus.
/// </summary>
public sealed class AtomicFileWriter : IFileWriter
{
    private readonly IFileRetry _retry;

    private readonly IFileSystem _fileSystem;

    public AtomicFileWriter(IFileRetry retry, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(retry);
        ArgumentNullException.ThrowIfNull(fileSystem);

        _fileSystem = fileSystem;
        _retry = retry;
    }

    public void Write(string path, byte[] content)
    {
        var temporary = Path.Combine(Path.GetDirectoryName(path)!, $".{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(content);
                stream.Flush(flushToDisk: true);
            }

            _retry.Run(() =>
            {
                if (_fileSystem.File.Exists(path))
                {
                    // Replace keeps the permissions and attributes of the replaced file.
                    _fileSystem.File.Replace(temporary, path, destinationBackupFileName: null);
                }
                else
                {
                    _fileSystem.File.Move(temporary, path);
                }
            });
        }
        finally
        {
            _fileSystem.File.Delete(temporary);
        }
    }

    public void Delete(string path) => _retry.Run(() => _fileSystem.File.Delete(path));
}