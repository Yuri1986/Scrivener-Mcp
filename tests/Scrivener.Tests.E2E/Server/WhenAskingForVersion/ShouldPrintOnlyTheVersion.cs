namespace Scrivener.Tests.E2E.Server.WhenAskingForVersion;

public sealed class ShouldPrintOnlyTheVersion : ServerTestBase
{
    [Test]
    public async Task OnStdout()
    {
        var (output, exitCode) = await RunCommand(PublishedExe, "--version");

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(output).Matches(@"^[0-9]+\.[0-9]+\.[0-9]+(-[a-z]+(\.[0-9]+)?)?\r?\n$");
    }
}