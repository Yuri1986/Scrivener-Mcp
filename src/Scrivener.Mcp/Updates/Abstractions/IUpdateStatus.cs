namespace Scrivener.Mcp.Updates.Abstractions;

/// <summary>What the server knows about its own updates. With <c>CheckForUpdates=false</c> there is nothing to say.</summary>
public interface IUpdateStatus
{
    /// <summary>An update waiting for a restart or one to offer; <c>null</c> when there is nothing to report.</summary>
    string? Status { get; }

    /// <summary>Why the last check failed; <c>null</c> when it succeeded, has not finished yet or checking is off.</summary>
    string? Failure { get; }
}