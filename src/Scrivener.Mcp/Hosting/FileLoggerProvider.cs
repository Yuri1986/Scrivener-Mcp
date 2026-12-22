using System.Globalization;
using Microsoft.Extensions.Logging;

namespace Scrivener.Mcp.Hosting;

/// <summary>Prosty log do pliku dziennego. Błąd zapisu logu nigdy nie zatrzymuje serwera.</summary>
public sealed class FileLoggerProvider(string directory) : ILoggerProvider
{
    private readonly Lock gate = new();

    public static string DefaultDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ScrivenerMcp", "logs");

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    public void Dispose() { }

    private void Write(string line)
    {
        lock (gate)
        {
            try
            {
                Directory.CreateDirectory(directory);
                var name = $"scrivener-mcp-{DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}.log";
                File.AppendAllText(Path.Combine(directory, name), line + Environment.NewLine);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Console.Error.WriteLine($"Nie udało się zapisać logu: {e.Message}");
            }
        }
    }

    private sealed class FileLogger(FileLoggerProvider owner, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var time = DateTimeOffset.Now.ToString("O", CultureInfo.InvariantCulture);
            owner.Write($"{time} {logLevel} {category}: {formatter(state, exception)}{(exception is null ? "" : "\n" + exception)}");
        }
    }
}
