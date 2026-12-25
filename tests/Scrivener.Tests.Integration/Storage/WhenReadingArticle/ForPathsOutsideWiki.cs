using System.Diagnostics;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Platform.Services;

namespace Scrivener.Tests.Integration.Storage.WhenReadingArticle;

public sealed class ForPathsOutsideWiki : WikiReadingTestBase
{
    [Theory]
    [InlineData("../outside.md")]
    [InlineData("Postacie/../../outside.md")]
    [InlineData("Postacie/..\\..\\outside")]
    [InlineData("/etc/outside.md")]
    [InlineData("C:\\Writing\\outside.md")]
    [InlineData("Postacie/Ala.md:stream ń.md")]
    [InlineData(".tool/settings.md")]
    [InlineData("")]
    public void AreRefused(string path) =>
        Assert.Contains("path", Assert.Throws<ScrivenerException>(() => Store("markdown").Read(path)).Message, StringComparison.Ordinal);

    [Fact]
    public void IgnoresAndRefusesLinksLeadingOutside()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Creating links on Windows requires privileges; the junction test covers directories.");
        var (root, outside) = PrepareOutside();
        File.CreateSymbolicLink(Path.Combine(root, "file.md"), Path.Combine(outside, "secret.md"));
        Directory.CreateSymbolicLink(Path.Combine(root, "directory"), outside);

        AssertOutsideIsRefused(root, "file.md", "directory/secret.md");
    }

    [WindowsOnlyFact]
    public void IgnoresAndRefusesJunctionLeadingOutside()
    {
        var (root, outside) = PrepareOutside();
        var start = new ProcessStartInfo("cmd.exe") { CreateNoWindow = true };
        foreach (var argument in new[] { "/c", "mklink", "/J", Path.Combine(root, "directory"), outside })
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)!;
        process.WaitForExit();
        Assert.Equal(0, process.ExitCode);

        AssertOutsideIsRefused(root, "directory/secret.md");
        Directory.Delete(Path.Combine(root, "directory"));
    }
}