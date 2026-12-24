namespace Scrivener.Core.IO;

/// <summary>Writing and deleting project files. A separate interface makes it possible to test a failure halfway through a change.</summary>
public interface IFileWriter
{
    void Write(string path, byte[] content);

    void Delete(string path);
}

/// <summary>
/// Writes through a temporary file in the same directory and a swap, so a reader never sees half a file.
/// Waits out short locks taken by OneDrive or an antivirus.
/// </summary>
public sealed class AtomicFileWriter : IFileWriter
{
    private static readonly TimeSpan[] Delays = [.. new[] { 50, 100, 200, 400, 800, 1600 }.Select(ms => TimeSpan.FromMilliseconds(ms))];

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

            Retry(() =>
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

    public void Delete(string path) => Retry(() => File.Delete(path));

    /// <summary>Retries a file operation as long as the lock may be temporary (about 3 seconds in total).</summary>
    public static void Retry(Action action)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                action();
                return;
            }
            catch (Exception e) when (attempt < Delays.Length && IsTransient(e))
            {
                Thread.Sleep(Delays[attempt]);
            }
        }
    }

    private static bool IsTransient(Exception e) =>
        e is UnauthorizedAccessException
        || (e is IOException and not (FileNotFoundException or DirectoryNotFoundException or PathTooLongException));
}
