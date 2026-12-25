using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.E2E.Server.WhenCallingWriteTools;

public sealed class ForProjectFromScrivener : ServerTestBase
{
    [Test]
    public async Task ChangesItAndUndoes()
    {
        var (text, isError) = await Call("set_synopsis", new() { ["document"] = TestProject.Scene2, ["text"] = "New źrenica" });
        await Assert.That(isError).IsFalse().Because(text);
        (text, isError) = await Call("add_keywords", new() { ["document"] = TestProject.Scene2, ["keywords"] = NewKeywords });
        await Assert.That(isError).IsFalse().Because(text);
        await Assert.That(text).Contains("\"createdKeywords\":[\"fresh trope ż\"]");

        (text, _) = await Call("get_metadata", new() { ["document"] = TestProject.Scene2 });
        await Assert.That(text).Contains("New źrenica");
        await Assert.That(text).Contains("fresh trope ż");
        (text, _) = await Call("server_status");
        await Assert.That(text).Contains("add_keywords");

        (text, isError) = await Call("undo_last_change");
        await Assert.That(isError).IsFalse().Because(text);
        (text, _) = await Call("get_metadata", new() { ["document"] = TestProject.Scene2 });
        await Assert.That(text).DoesNotContain("fresh trope ż");
    }
}