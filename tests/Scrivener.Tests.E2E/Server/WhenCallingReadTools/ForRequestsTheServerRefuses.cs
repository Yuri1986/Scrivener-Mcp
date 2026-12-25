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
}