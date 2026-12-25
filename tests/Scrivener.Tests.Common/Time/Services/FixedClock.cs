namespace Scrivener.Tests.Common.Time.Services;

/// <summary>23 December 2026, 18:30 in the time zone of the computer, because dates in a project are local.</summary>
public sealed class FixedClock : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new DateTimeOffset(new DateTime(2026, 12, 23, 18, 30, 0, DateTimeKind.Local)).ToUniversalTime();
}