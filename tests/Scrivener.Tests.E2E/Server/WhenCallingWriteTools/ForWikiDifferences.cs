using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.E2E.Server.WhenCallingWriteTools;

public sealed class ForWikiDifferences : ServerTestBase
{
    private static readonly int[] FirstTwo = [1, 2];
    private static readonly int[] Second = [2];

    [Test]
    public async Task ChoicesReachTheServer()
    {
        var (text, isError) = await Call("resolve_differences", new() { ["document"] = TestProject.Scene1, ["version"] = "x", ["fromWiki"] = FirstTwo, ["fromScrivener"] = Second });
        await Assert.That(isError).IsTrue();
        await Assert.That(text).Contains("Both sides were chosen for: 2");

        (text, isError) = await Call("resolve_differences", new() { ["document"] = TestProject.Scene1, ["fromWiki"] = Second });
        await Assert.That(isError).IsTrue();
        await Assert.That(text).Contains("Give the version of the list");
    }
}