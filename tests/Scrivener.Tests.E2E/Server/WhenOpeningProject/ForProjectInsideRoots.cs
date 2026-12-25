namespace Scrivener.Tests.E2E.Server.WhenOpeningProject;

public sealed class ForProjectInsideRoots : ServerTestBase
{
    [Fact]
    public async Task ReportsTheProject()
    {
        var (text, isError) = await Call("open_project", new() { ["path"] = Fixture.DirectoryPath });

        Assert.False(isError, text);
        Assert.Contains("Przykład Testowy", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ServerStatus_ShowsTheSettingsTheServerStartedWith()
    {
        var (text, isError) = await Call("server_status");

        Assert.False(isError, text);
        Assert.Contains("\"allowWrites\":true", text, StringComparison.Ordinal);
        Assert.Contains("\"wikiDialect\":\"wikilinks\"", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PullOfEverything_HasNothingToDoWithoutLinks()
    {
        var (text, isError) = await Call("pull_from_wiki", new() { ["all"] = true });

        Assert.False(isError, text);
        Assert.Contains("There is nothing to pull", text, StringComparison.Ordinal);
    }
}