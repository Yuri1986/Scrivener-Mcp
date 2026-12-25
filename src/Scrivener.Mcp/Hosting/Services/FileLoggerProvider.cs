using System.Globalization;

using Microsoft.Extensions.Logging;

namespace Scrivener.Mcp.Hosting.Services;

/// <summary>Simple log to a daily file. A logging error never stops the server.</summary>
public sealed class FileLoggerProvider : ILoggerProvider
{
    private readonly string _directory;
    private readonly TimeProvider _clock;
    private readonly Lock _gate = new();

    public FileLoggerProvider(string directory, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(directory);
        ArgumentNullException.ThrowIfNull(clock);

        _directory = directory;
        _clock = clock;
    }

    public static string DefaultDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ScrivenerMcp", "logs");

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    public void Dispose() { }

    private void Write(string line)
    {
        lock (_gate)
        {
            try
            {
                Directory.CreateDirectory(_directory);
                var name = $"scrivener-mcp-{_clock.GetLocalNow().ToString("yyyyMMdd", CultureInfo.InvariantCulture)}.log";
                File.AppendAllText(Path.Combine(_directory, name), line + Environment.NewLine);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Console.Error.WriteLine($"Could not write the log: {e.Message}");
            }
        }
    }

    private sealed class FileLogger : ILogger
    {
        private readonly FileLoggerProvider _owner;
        private readonly string _category;

        public FileLogger(FileLoggerProvider owner, string category)
        {
            ArgumentNullException.ThrowIfNull(owner);
            ArgumentNullException.ThrowIfNull(category);

            _owner = owner;
            _category = category;
        }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var time = _owner._clock.GetLocalNow().ToString("O", CultureInfo.InvariantCulture);
            _owner.Write($"{time} {logLevel} {_category}: {formatter(state, exception)}{(exception is null ? "" : "\n" + exception)}");
        }
    }
}