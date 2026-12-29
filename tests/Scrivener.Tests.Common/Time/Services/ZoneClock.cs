namespace Scrivener.Tests.Common.Time.Services;

/// <summary>A clock in a time zone that no test computer is likely to be in: five and a half hours ahead of UTC, all year.</summary>
public sealed class ZoneClock : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone("Test", new TimeSpan(5, 30, 0), "Test", "Test");

    public override DateTimeOffset GetUtcNow() => new(2026, 12, 23, 13, 0, 0, TimeSpan.Zero);
}