using Scrivener.Core.IO.Abstractions;

namespace Scrivener.Core.IO.Services;

/// <summary>
/// Writes through a temporary file in the same directory and a swap, so a reader never sees half a file.
/// Waits out short locks taken by OneDrive or an antivirus.
/// </summary>
public sealed class AtomicFileWriter : IFileWriter
{
    private readonly IFileRetry _retry;

    public AtomicFileWriter(IFileRetry retry)
    {
        ArgumentNullException.ThrowIfNull(retry);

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
                if (File.Exists(path))
                {
                    // Replace keeps the permissions and attributes of the replaced file.
                    File.Replace(temporary, path, destinationBackupFileName: null);
                }
                else
                {
                    File.Move(temporary, path);
                }
            });
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    public void Delete(string path) => _retry.Run(() => File.Delete(path));
}