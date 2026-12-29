using Scrivener.Mcp.Updates.Models;

namespace Scrivener.Mcp.Updates.Abstractions;

/// <summary>Swaps the exe of one installation of the server and keeps the version before the swap.</summary>
internal interface IUpdateInstaller
{
    /// <summary>The version that will run next time; <c>null</c> when the exe is missing or has no version.</summary>
    ReleaseVersion? Installed { get; }

    /// <summary>The version kept from before the last swap; <c>null</c> when there is none.</summary>
    ReleaseVersion? Previous { get; }

    /// <summary>Where the version from before the last swap is kept.</summary>
    string PreviousPath { get; }

    /// <summary>
    /// Installs the exe from the package. Runs it on trial before the swap, so a file that is damaged or blocked by Windows changes nothing.
    /// </summary>
    Task InstallAsync(ReleaseVersion version, byte[] package, CancellationToken cancellationToken);

    /// <summary>Swaps the current and the previous version, so repeating it returns to the newer one.</summary>
    void Rollback();
}