namespace Scrivener.Mcp.Updates;

/// <summary>The update status of a server that does not check for updates.</summary>
internal sealed class NoUpdateStatus : IUpdateStatus
{
    public string? Status => null;

    public string? Failure => null;
}