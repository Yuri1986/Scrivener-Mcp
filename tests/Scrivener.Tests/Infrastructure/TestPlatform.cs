namespace Scrivener.Tests.Infrastructure;

/// <summary>Warunki platformy używane przez atrybuty pomijania testów.</summary>
public static class TestPlatform
{
    public static bool IsWindows => OperatingSystem.IsWindows();

    public const string WindowsOnlySkipReason =
        "Test wymaga Windows (Category=WindowsOnly). Pomijany poza Windows; uruchamiany w CI na windows-latest.";
}
