namespace Scrivener.Tests.E2E.Server.WhenAskingForVersion;

public sealed class ShouldPrintOnlyTheVersion : ServerTestBase
{
    [Fact]
    public async Task OnStdout()
    {
        var (output, exitCode) = await RunCommand(PublishedExe, "--version");

        Assert.Equal(0, exitCode);
        Assert.Matches(@"^[0-9]+\.[0-9]+\.[0-9]+(-[a-z]+(\.[0-9]+)?)?\r?\n$", output);
    }
}