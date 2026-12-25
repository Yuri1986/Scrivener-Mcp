
using Scrivener.Core.Common.Exceptions;
using Scrivener.Mcp.Updates.Models;

namespace Scrivener.Mcp.Updates.Services;

/// <summary>Update path shared by the install_update tool and the <c>ScrivenerMcp.exe update</c> command.</summary>
internal sealed class Updater
{
    private readonly GitHubReleases _releases;
    private readonly Func<UpdateInstaller> _installer;

    public Updater(GitHubReleases releases, Func<UpdateInstaller> installer, ReleaseVersion running)
    {
        ArgumentNullException.ThrowIfNull(releases);
        ArgumentNullException.ThrowIfNull(installer);
        ArgumentNullException.ThrowIfNull(running);

        _releases = releases;
        _installer = installer;
        Running = running;
    }

    public ReleaseVersion Running { get; }

    /// <summary>The newest release in the channel, even when it is not newer than the running one; <c>null</c> when the channel is empty.</summary>
    public async Task<Release?> FindLatestAsync(ReleaseKind channel, CancellationToken cancellationToken) =>
        (await _releases.ListAsync(cancellationToken).ConfigureAwait(false)).FirstOrDefault(r => r.Version.Kind >= channel);

    public async Task<Release> FindAsync(ReleaseVersion version, CancellationToken cancellationToken) =>
        (await _releases.ListAsync(cancellationToken).ConfigureAwait(false)).FirstOrDefault(r => r.Version == version)
        ?? throw new ScrivenerException($"There is no release {version}. Releases rc and dev disappear once the stable version is released.");

    /// <summary>Downloads and installs a release. Returns information for the author.</summary>
    public async Task<string> InstallAsync(Release release, CancellationToken cancellationToken)
    {
        var target = _installer();
        if (release.Version == target.Installed)
        {
            return $"Version {release.Version} is already installed. {Restart}";
        }

        var package = await _releases.DownloadAsync(release, cancellationToken).ConfigureAwait(false);
        await target.InstallAsync(release.Version, package, cancellationToken).ConfigureAwait(false);
        return $"Installed version {release.Version}. {Restart}\nThe previous version was kept as {target.PreviousPath}. " +
            $"To return to it, run that file in a terminal with the argument {UpdateCommand.RollbackArgument}.";
    }

    public string Rollback()
    {
        var target = _installer();
        target.Rollback();
        return $"Restored the previous version ({target.Installed?.ToString() ?? "number unknown"}). {Restart}\n" +
            $"The version you are returning from was kept as {target.PreviousPath}.";
    }

    /// <summary>The version that replaces the running one after a restart; <c>null</c> when there is none.</summary>
    public ReleaseVersion? WaitingForRestart
    {
        get
        {
            try
            {
                return _installer().Installed is { } installed && installed != Running ? installed : null;
            }
            catch (ScrivenerException)
            {
                return null; // A development build is not updated this way.
            }
        }
    }

    /// <summary>Whether a release is worth offering: it is newer, does not wait for a restart and the author has not rolled back from it.</summary>
    public bool ShouldOffer(Release release)
    {
        if (!release.Version.IsNewerThan(Running))
        {
            return false;
        }

        try
        {
            var target = _installer();
            return release.Version != target.Installed && release.Version != target.Previous;
        }
        catch (ScrivenerException)
        {
            // A development build: the installation will fail, but the information about the version is true.
            return true;
        }
    }

    internal const string Restart = "It takes effect after Claude Desktop is closed completely (also from the tray) and started again.";
}