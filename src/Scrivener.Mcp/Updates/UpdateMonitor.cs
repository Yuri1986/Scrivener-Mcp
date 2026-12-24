using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Scrivener.Core.Configuration;

namespace Scrivener.Mcp.Updates;

/// <summary>
/// Sprawdza w tle, czy jest nowa wersja, przy starcie i potem co 12 godzin. Brak sieci trafia tylko do logu: nie opóźnia startu ani narzędzi.
/// </summary>
internal sealed partial class UpdateMonitor(Updater updater, IOptions<ServerOptions> options, ILogger<UpdateMonitor> logger) : BackgroundService
{
    private const int MaxNotesChars = 1500;

    private volatile Release? latest;
    private volatile string? failure;
    private int announced = 1;

    /// <summary>Why the last check failed; <c>null</c> when it succeeded or has not finished yet.</summary>
    public string? Failure => failure;

    /// <summary>Informacja o nowej wersji; <c>null</c>, gdy nie ma czego proponować.</summary>
    public string? Notice => latest is { } release && updater.ShouldOffer(release) ? Describe(release) : null;

    /// <summary>To samo co <see cref="Notice"/>, ale tylko raz po każdym sprawdzeniu, żeby nie powtarzać się przy każdym narzędziu.</summary>
    public string? TakeNotice() => Interlocked.Exchange(ref announced, 1) == 0 ? Notice : null;

    public async Task CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            latest = await updater.FindLatestAsync(ReleaseVersion.ParseChannel(options.Value.UpdateChannel), cancellationToken).ConfigureAwait(false);
            failure = null;
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            failure = e.Message;
            throw;
        }

        Volatile.Write(ref announced, 0);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (true)
        {
            var delay = TimeSpan.FromHours(12);
            try
            {
                await CheckAsync(stoppingToken).ConfigureAwait(false);
            }
#pragma warning disable CA1031 // Wyjątek z usługi w tle zatrzymałby cały serwer.
            catch (Exception e) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                LogFailure(logger, e.Message);
                delay = TimeSpan.FromHours(1);
            }

            await Task.Delay(delay, stoppingToken).ConfigureAwait(false);
        }
    }

    private string Describe(Release release)
    {
        var notes = release.Notes.ReplaceLineEndings("\n").Split("\n## Instalacja")[0].Trim();
        notes = notes.Length > MaxNotesChars ? notes[..MaxNotesChars] + "…" : notes;
        return $"Jest nowa wersja serwera Scrivenera: {release.Version} (działa {updater.Running}). Powiedz o tym autorowi, streść zmiany i zapytaj, czy ją " +
            $"zainstalować. Bez jego wyraźnej zgody nie wywołuj install_update.\n{release.Url}\n\n{notes}";
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Nie sprawdzono, czy jest nowa wersja: {Reason}")]
    private static partial void LogFailure(ILogger logger, string reason);
}
