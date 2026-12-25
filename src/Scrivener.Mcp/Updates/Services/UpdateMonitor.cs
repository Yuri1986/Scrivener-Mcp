using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Scrivener.Core.Configuration.Models;
using Scrivener.Mcp.Updates.Abstractions;
using Scrivener.Mcp.Updates.Models;


namespace Scrivener.Mcp.Updates.Services;

/// <summary>
/// Checks in the background for a new version, at the start and then every 12 hours. A missing network only reaches the log: it delays neither the start nor the tools.
/// </summary>
internal sealed partial class UpdateMonitor : BackgroundService, IUpdateStatus
{
    private const int MaxNotesChars = 1500;

    private readonly Updater _updater;
    private readonly IOptions<ServerOptions> _options;
    private readonly ILogger<UpdateMonitor> _logger;
    private volatile Release? _latest;
    private volatile string? _failure;
    private int _announced = 1;

    public UpdateMonitor(Updater updater, IOptions<ServerOptions> options, ILogger<UpdateMonitor> logger)
    {
        ArgumentNullException.ThrowIfNull(updater);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _updater = updater;
        _options = options;
        _logger = logger;
    }

    /// <summary>Why the last check failed; <c>null</c> when it succeeded or has not finished yet.</summary>
    public string? Failure => _failure;

    /// <summary>Information about a new version; <c>null</c> when there is nothing to offer.</summary>
    public string? Notice => _latest is { } release && _updater.ShouldOffer(release) ? Describe(release) : null;

    /// <summary>What <c>server_status</c> says about updates: one waiting for a restart or one to offer.</summary>
    public string? Status => _updater.WaitingForRestart is { } version
        ? $"Version {version} is already installed (version {_updater.Running} is running). {Updater.Restart}"
        : Notice;

    /// <summary>The same as <see cref="Notice"/>, but only once after each check, so that it is not repeated with every tool.</summary>
    public string? TakeNotice() => Interlocked.Exchange(ref _announced, 1) == 0 ? Notice : null;

    public async Task CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            _latest = await _updater.FindLatestAsync(ReleaseVersion.ParseChannel(_options.Value.UpdateChannel), cancellationToken).ConfigureAwait(false);
            _failure = null;
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            _failure = e.Message;
            throw;
        }

        Volatile.Write(ref _announced, 0);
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
                LogFailure(_logger, e.Message);
                delay = TimeSpan.FromHours(1);
            }

            await Task.Delay(delay, stoppingToken).ConfigureAwait(false);
        }
    }

    private string Describe(Release release)
    {
        var notes = release.Notes.ReplaceLineEndings("\n").Split("\n## Installation")[0].Trim();
        notes = notes.Length > MaxNotesChars ? notes[..MaxNotesChars] + "…" : notes;
        return $"There is a new version of the Scrivener server: {release.Version} (running: {_updater.Running}). Tell the author, summarize the changes and ask whether to " +
            $"install it. Do not call install_update without their explicit consent.\n{release.Url}\n\n{notes}";
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not check for a new version: {Reason}")]
    private static partial void LogFailure(ILogger logger, string reason);
}