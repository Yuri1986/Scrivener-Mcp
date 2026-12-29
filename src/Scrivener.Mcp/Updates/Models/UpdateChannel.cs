using Scrivener.Core.Common.Exceptions;

namespace Scrivener.Mcp.Updates.Models;

/// <summary>An update channel: stable, rc (stable releases too) or dev (all of them).</summary>
internal sealed record UpdateChannel
{
    private UpdateChannel(ReleaseKind lowest) => Lowest = lowest;

    /// <summary>The lowest kind of release the channel covers.</summary>
    public ReleaseKind Lowest { get; }

    /// <summary>Reads the channel as the settings and the <c>--channel</c> argument write it. No text means stable.</summary>
    public static UpdateChannel Parse(string? text) => text?.Trim().ToLowerInvariant() switch
    {
        null or "" or "stable" => new(ReleaseKind.Stable),
        "rc" => new(ReleaseKind.Rc),
        "dev" => new(ReleaseKind.Dev),
        _ => throw new ScrivenerException($"Unknown update channel “{text}”. Allowed: stable, rc, dev."),
    };

    public bool Covers(ReleaseVersion version)
    {
        ArgumentNullException.ThrowIfNull(version);

        return version.Kind >= Lowest;
    }

    public override string ToString() => Lowest switch
    {
        ReleaseKind.Rc => "rc",
        ReleaseKind.Dev => "dev",
        _ => "stable",
    };
}