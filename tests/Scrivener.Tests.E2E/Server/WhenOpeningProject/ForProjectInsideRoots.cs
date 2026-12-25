namespace Scrivener.Tests.E2E.Server.WhenOpeningProject;

public sealed class ForProjectInsideRoots : ServerTestBase
{
    [Test]
    public async Task ReportsTheProject()
    {
        var (text, isError) = await Call("open_project", new() { ["path"] = Fixture.DirectoryPath });

        await Assert.That(isError).IsFalse().Because(text);
        await Assert.That(text).Contains("Przykład Testowy");
    }

    [Test]
    public async Task ServerStatus_ShowsTheSettingsTheServerStartedWith()
    {
        var (text, isError) = await Call("server_status");

        await Assert.That(isError).IsFalse().Because(text);
        await Assert.That(text).Contains("\"allowWrites\":true");
        await Assert.That(text).Contains("\"wikiDialect\":\"wikilinks\"");
    }

    [Test]
    public async Task PullOfEverything_HasNothingToDoWithoutLinks()
    {
        var (text, isError) = await Call("pull_from_wiki", new() { ["all"] = true });

        await Assert.That(isError).IsFalse().Because(text);
        await Assert.That(text).Contains("There is nothing to pull");
    }
}