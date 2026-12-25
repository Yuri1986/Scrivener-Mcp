using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.E2E.Server.WhenCallingReadTools;

public sealed class ForRequestsTheServerRefuses : ServerTestBase
{
    [Fact]
    public async Task ProjectOutsideRoots_IsAnErrorResult()
    {
        var (text, isError) = await Call("open_project", new() { ["path"] = Path.GetTempPath() });

        Assert.True(isError);
        Assert.Contains("outside ProjectRoots", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UnknownLabel_ListsTheLabelsOfTheProject()
    {
        var (text, isError) = await Call("query_by_metadata", new() { ["label"] = "POV: Nobody" });

        Assert.True(isError);
        Assert.Contains("POV: Borys", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UnlinkOfUnlinkedDocument_IsAnErrorResult()
    {
        var (text, isError) = await Call("unlink", new() { ["document"] = TestProject.Scene1 });

        Assert.True(isError);
        Assert.Contains("is not linked", text, StringComparison.Ordinal);
    }
}