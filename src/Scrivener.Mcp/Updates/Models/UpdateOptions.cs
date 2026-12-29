namespace Scrivener.Mcp.Updates.Models;

/// <summary>
/// The two settings an update needs, as they are written. The channel stays text until an updater first needs it, because an unknown
/// channel must stop neither the server, nor a rollback, nor an update to a version given by number.
/// </summary>
/// <param name="Channel">The <c>UpdateChannel</c> setting; no text means stable.</param>
/// <param name="Token">The <c>GitHubToken</c> setting; needed only for a private repository.</param>
internal sealed record UpdateOptions(string? Channel, string? Token)
{
    /// <summary>The stable channel and no token.</summary>
    public static UpdateOptions Default { get; } = new(null, null);
}