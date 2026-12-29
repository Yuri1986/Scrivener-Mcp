namespace Scrivener.Wiki.Synchronization.Models;

/// <summary>One pair of a pull of all pairs: either its result or the reason it was refused.</summary>
/// <param name="Pair">The pair as it was before the pull.</param>
/// <param name="Result">What the pull did; <c>null</c> when it was refused.</param>
/// <param name="Refusal">Why the pull was refused; <c>null</c> when it was not.</param>
public sealed record PullAttempt(LinkStatus Pair, SyncResult? Result, string? Refusal);
