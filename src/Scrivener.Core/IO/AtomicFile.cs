namespace Scrivener.Core.IO;

/// <summary>Zapis i usuwanie plików projektu. Osobny interfejs pozwala testować awarię w połowie zmiany.</summary>
public interface IFileWriter
{
    void Write(string path, byte[] content);

    void Delete(string path);
}

/// <summary>
/// Zapis przez plik tymczasowy w tym samym katalogu i podmianę, więc czytający nigdy nie widzi połowy pliku.
/// Blokady zakładane na chwilę przez OneDrive lub antywirus są przeczekiwane.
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
                    // Replace zachowuje uprawnienia i atrybuty podmienianego pliku.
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

    /// <summary>Powtarza operację na pliku, dopóki blokada może być chwilowa (łącznie około 3 sekund).</summary>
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
