using Scrivener.Core.Common.Exceptions;
using Scrivener.Mcp.Updates.Abstractions;
using Scrivener.Mcp.Updates.Models;

namespace Scrivener.Mcp.Updates.Services;

internal sealed class Updater : IUpdater
{
    internal const string Restart = "It takes effect after Claude Desktop is closed completely (also from the tray) and started again.";

    private readonly GitHubReleases _releases;
    private readonly Func<IUpdateInstaller?> _installer;
    private readonly Lazy<UpdateChannel> _channel;

    /// <param name="releases">The releases of this repository.</param>
    /// <param name="installer">The installer of the running server; gives <c>null</c> when this process cannot be updated.</param>
    /// <param name="running">The version of the running server.</param>
    /// <param name="channel">The channel from the settings, read on first use and refused then when it is unknown.</param>
    public Updater(GitHubReleases releases, Func<IUpdateInstaller?> installer, ReleaseVersion running, Lazy<UpdateChannel> channel)
    {
        ArgumentNullException.ThrowIfNull(releases);
        ArgumentNullException.ThrowIfNull(installer);
        ArgumentNullException.ThrowIfNull(running);
        ArgumentNullException.ThrowIfNull(channel);

        _releases = releases;
        _installer = installer;
        Running = running;
        _channel = channel;
    }

    public ReleaseVersion Running { get; }

    public ReleaseVersion? WaitingForRestart =>
        _installer() is { Installed: { } installed } && installed != Running ? installed : null;

    public async Task<Release?> FindLatestAsync(CancellationToken cancellationToken)
    {
        var channel = _channel.Value;
        return (await _releases.ListAsync(cancellationToken).ConfigureAwait(false)).FirstOrDefault(r => channel.Covers(r.Version));
    }

    public async Task<Release> FindAsync(ReleaseVersion version, CancellationToken cancellationToken) =>
        (await _releases.ListAsync(cancellationToken).ConfigureAwait(false)).FirstOrDefault(r => r.Version == version)
        ?? throw new ScrivenerException($"There is no release {version}. Releases rc and dev disappear once the stable version is released.");

    public async Task<string> InstallAsync(Release release, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(release);

        var target = Installer();
        if (release.Version == target.Installed)
        {
            return $"Version {release.Version} is already installed. {Restart}";
        }

        var package = await _releases.DownloadAsync(release, cancellationToken).ConfigureAwait(false);
        await target.InstallAsync(release.Version, package, cancellationToken).ConfigureAwait(false);
        return $"Installed version {release.Version}. {Restart}\nThe previous version was kept as {target.PreviousPath}. " +
            $"To return to it, run that file in a terminal with the argument {UpdateCommand.RollbackArgument}.";
    }

    public async Task<string> InstallNewerAsync(ReleaseVersion version, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(version);

        var channel = _channel.Value;
        return !channel.Covers(version)
            ? throw new ScrivenerException($"Version {version} is outside the “{channel}” channel. " +
                "The author can change the channel in appsettings.json (UpdateChannel) or install the version with the command ScrivenerMcp.exe update.")
            : !version.IsNewerThan(Running)
            ? throw new ScrivenerException($"Version {version} is not newer than the running one ({Running}). " +
                "The author can return to an older one in a terminal: ScrivenerMcp.exe rollback.")
            : await InstallAsync(await FindAsync(version, cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);
    }

    public string Rollback()
    {
        var target = Installer();
        target.Rollback();
        return $"Restored the previous version ({target.Installed?.ToString() ?? "number unknown"}). {Restart}\n" +
            $"The version you are returning from was kept as {target.PreviousPath}.";
    }

    public bool ShouldOffer(Release release)
    {
        ArgumentNullException.ThrowIfNull(release);

        if (!release.Version.IsNewerThan(Running))
        {
            return false;
        }

        // A process that cannot be updated still learns of the version: installing it will be refused, but the news is true.
        return _installer() is not { } target || (release.Version != target.Installed && release.Version != target.Previous);
    }

    private IUpdateInstaller Installer() =>
        _installer() ?? throw new ScrivenerException("Updating works only for a released ScrivenerMcp.exe, on Windows.");
}