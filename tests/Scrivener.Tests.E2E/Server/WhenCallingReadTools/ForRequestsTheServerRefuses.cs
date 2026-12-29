using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.E2E.Server.WhenCallingReadTools;

public sealed class ForRequestsTheServerRefuses : ServerTestBase
{
    [Test]
    public async Task ProjectOutsideRoots_IsAnErrorResult()
    {
        var (text, isError) = await Call("open_project", new() { ["path"] = Path.GetTempPath() });

        await Assert.That(isError).IsTrue();
        await Assert.That(text).Contains("outside ProjectRoots");
    }

    [Test]
    public async Task UnknownLabel_ListsTheLabelsOfTheProject()
    {
        var (text, isError) = await Call("query_by_metadata", new() { ["label"] = "POV: Nobody" });

        await Assert.That(isError).IsTrue();
        await Assert.That(text).Contains("POV: Borys");
    }

    [Test]
    public async Task UnlinkOfUnlinkedDocument_IsAnErrorResult()
    {
        var (text, isError) = await Call("unlink", new() { ["document"] = TestProject.Scene1 });

        await Assert.That(isError).IsTrue();
        await Assert.That(text).Contains("is not linked");
    }

    /// <summary>A refusal may quote the project, here the names of its labels. The log gets the fact and never the reason.</summary>
    [Test]
    public async Task Refusal_IsLoggedWithoutItsText()
    {
        var (text, _) = await Call("query_by_metadata", new() { ["label"] = "POV: Nobody" });
        await Assert.That(text).Contains("POV: Borys");

        await Assert.That(await LogLine("refused the request")).Contains("query_by_metadata");
        await Assert.That(ServerLog.Where(l => l.Contains("POV: Borys", StringComparison.Ordinal) || l.Contains("unhandled exception", StringComparison.Ordinal))).IsEmpty();
    }
}