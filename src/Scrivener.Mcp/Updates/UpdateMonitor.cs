using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Scrivener.Core.Configuration;

namespace Scrivener.Mcp.Updates;

/// <summary>
/// Checks in the background for a new version, at the start and then every 12 hours. A missing network only reaches the log: it delays neither the start nor the tools.
/// </summary>
internal sealed partial class UpdateMonitor(Updater updater, IOptions<ServerOptions> options, ILogger<UpdateMonitor> logger) : BackgroundService
{
    private const int MaxNotesChars = 1500;

    private volatile Release? latest;
    private volatile string? failure;
    private int announced = 1;

    /// <summary>Why the last check failed; <c>null</c> when it succeeded or has not finished yet.</summary>
    public string? Failure => failure;

    /// <summary>Information about a new version; <c>null</c> when there is nothing to offer.</summary>
    public string? Notice => latest is { } release && updater.ShouldOffer(release) ? Describe(release) : null;

    /// <summary>What <c>server_status</c> says about updates: one waiting for a restart or one to offer.</summary>
    public string? Status => updater.WaitingForRestart is { } version
        ? $"Version {version} is already installed (version {updater.Running} is running). {Updater.Restart}"
        : Notice;

    /// <summary>The same as <see cref="Notice"/>, but only once after each check, so that it is not repeated with every tool.</summary>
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
#pragma warning disable CA1031 // An exception from a background service would stop the whole server.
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
        var notes = release.Notes.ReplaceLineEndings("\n").Split("\n## Installation")[0].Trim();
        notes = notes.Length > MaxNotesChars ? notes[..MaxNotesChars] + "…" : notes;
        return $"There is a new version of the Scrivener server: {release.Version} (running: {updater.Running}). Tell the author, summarize the changes and ask whether to " +
            $"install it. Do not call install_update without their explicit consent.\n{release.Url}\n\n{notes}";
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not check for a new version: {Reason}")]
    private static partial void LogFailure(ILogger logger, string reason);
}
