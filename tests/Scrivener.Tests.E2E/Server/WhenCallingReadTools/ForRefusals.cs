using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.E2E.Server.WhenCallingReadTools;

public sealed class ForRefusals : ServerTestBase
{
    [Fact]
    public async Task OpenProject_ReportsStateAndRefusesOutsideRoots()
    {
        var (text, isError) = await Call("open_project", new() { ["path"] = Fixture.DirectoryPath });
        Assert.False(isError, text);
        Assert.Contains("Przykład Testowy", text, StringComparison.Ordinal);

        (text, isError) = await Call("open_project", new() { ["path"] = Path.GetTempPath() });
        Assert.True(isError);
        Assert.Contains("outside ProjectRoots", text, StringComparison.Ordinal);

        (text, isError) = await Call("server_status");
        Assert.False(isError, text);

        (text, isError) = await Call("pull_from_wiki", new() { ["all"] = true });
        Assert.False(isError, text);
        Assert.Contains("There is nothing to pull", text, StringComparison.Ordinal);

        (text, isError) = await Call("unlink", new() { ["document"] = TestProject.Scene1 });
        Assert.True(isError);
        Assert.Contains("is not linked", text, StringComparison.Ordinal);

        (text, isError) = await Call("query_by_metadata", new() { ["label"] = "POV: Nobody" });
        Assert.True(isError);
        Assert.Contains("POV: Borys", text, StringComparison.Ordinal);
    }
}