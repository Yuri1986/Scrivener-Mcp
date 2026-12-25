using Scrivener.Core.IO.Abstractions;

namespace Scrivener.Core.IO.Services;

public sealed class FileRetry : IFileRetry
{
    private static readonly TimeSpan[] Delays = [.. new[] { 50, 100, 200, 400, 800, 1600 }.Select(ms => TimeSpan.FromMilliseconds(ms))];

    private readonly IPause _pause;

    public FileRetry(IPause pause)
    {
        ArgumentNullException.ThrowIfNull(pause);

        _pause = pause;
    }

    /// <summary>Retries a file operation as long as the lock may be temporary (about 3 seconds in total).</summary>
    public void Run(Action action)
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
                _pause.Wait(Delays[attempt]);
            }
        }
    }

    private static bool IsTransient(Exception e) =>
        e is UnauthorizedAccessException
        || (e is IOException and not (FileNotFoundException or DirectoryNotFoundException or PathTooLongException));
}