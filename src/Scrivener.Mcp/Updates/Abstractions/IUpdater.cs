using Scrivener.Mcp.Updates.Models;

namespace Scrivener.Mcp.Updates.Abstractions;

/// <summary>Update path shared by the install_update tool and the <c>ScrivenerMcp.exe update</c> command.</summary>
internal interface IUpdater
{
    /// <summary>The version of the running server.</summary>
    ReleaseVersion Running { get; }

    /// <summary>The version that replaces the running one after a restart; <c>null</c> when there is none.</summary>
    ReleaseVersion? WaitingForRestart { get; }

    /// <summary>
    /// The newest release in the channel from the settings, even when it is not newer than the running one; <c>null</c> when the channel is empty.
    /// Refuses an unknown channel before it asks the network.
    /// </summary>
    Task<Release?> FindLatestAsync(CancellationToken cancellationToken);

    /// <summary>The release with this number, from any channel. Refuses when there is none.</summary>
    Task<Release> FindAsync(ReleaseVersion version, CancellationToken cancellationToken);

    /// <summary>Downloads and installs a release, also an older one. Returns information for the author.</summary>
    Task<string> InstallAsync(Release release, CancellationToken cancellationToken);

    /// <summary>
    /// Installs the release with this number when it is in the channel from the settings and newer than the running server; refuses otherwise.
    /// Returns information for the author.
    /// </summary>
    Task<string> InstallNewerAsync(ReleaseVersion version, CancellationToken cancellationToken);

    /// <summary>Returns to the previous version. Returns information for the author.</summary>
    string Rollback();

    /// <summary>Whether a release is worth offering: it is newer, does not wait for a restart and the author has not rolled back from it.</summary>
    bool ShouldOffer(Release release);
}