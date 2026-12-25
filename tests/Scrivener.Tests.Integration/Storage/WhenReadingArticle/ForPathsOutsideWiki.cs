using System.Diagnostics;

using Scrivener.Core.Common.Exceptions;

using TUnit.Core.Enums;

namespace Scrivener.Tests.Integration.Storage.WhenReadingArticle;

public sealed class ForPathsOutsideWiki : WikiReadingTestBase
{
    [Test]
    [Arguments("../outside.md")]
    [Arguments("Postacie/../../outside.md")]
    [Arguments("Postacie/..\\..\\outside")]
    [Arguments("/etc/outside.md")]
    [Arguments("C:\\Writing\\outside.md")]
    [Arguments("Postacie/Ala.md:stream ń.md")]
    [Arguments(".tool/settings.md")]
    [Arguments("")]
    public async Task AreRefused(string path) =>
        await Assert.That(Assert.Throws<ScrivenerException>(() => Store("markdown").Read(path)).Message).Contains("path");

    [Test]
    public async Task IgnoresAndRefusesLinksLeadingOutside()
    {
        Skip.When(OperatingSystem.IsWindows(), "Creating links on Windows requires privileges; the junction test covers directories.");
        var (root, outside) = PrepareOutside();
        File.CreateSymbolicLink(Path.Combine(root, "file.md"), Path.Combine(outside, "secret.md"));
        Directory.CreateSymbolicLink(Path.Combine(root, "directory"), outside);

        await AssertOutsideIsRefused(root, "file.md", "directory/secret.md");
    }

    [Test]
    [RunOn(OS.Windows)]
    public async Task IgnoresAndRefusesJunctionLeadingOutside()
    {
        var (root, outside) = PrepareOutside();
        var start = new ProcessStartInfo("cmd.exe") { CreateNoWindow = true };
        foreach (var argument in new[] { "/c", "mklink", "/J", Path.Combine(root, "directory"), outside })
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)!;
        process.WaitForExit();
        await Assert.That(process.ExitCode).IsEqualTo(0);

        await AssertOutsideIsRefused(root, "directory/secret.md");
        Directory.Delete(Path.Combine(root, "directory"));
    }
}