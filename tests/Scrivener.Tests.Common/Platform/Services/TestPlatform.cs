namespace Scrivener.Tests.Common.Platform.Services;

/// <summary>Platform conditions used by the attributes that skip tests.</summary>
public static class TestPlatform
{
    public static bool IsWindows => OperatingSystem.IsWindows();

    public const string WindowsOnlySkipReason =
        "The test requires Windows (Category=WindowsOnly). Skipped elsewhere; run in CI on windows-latest.";
}