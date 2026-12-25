using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.E2E.Server.WhenCallingWriteTools;

public sealed class ForProjectFromScrivener : ServerTestBase
{
    [Fact]
    public async Task ChangesItAndUndoes()
    {
        var (text, isError) = await Call("set_synopsis", new() { ["document"] = TestProject.Scene2, ["text"] = "New źrenica" });
        Assert.False(isError, text);
        (text, isError) = await Call("add_keywords", new() { ["document"] = TestProject.Scene2, ["keywords"] = NewKeywords });
        Assert.False(isError, text);
        Assert.Contains("\"createdKeywords\":[\"fresh trope ż\"]", text, StringComparison.Ordinal);

        (text, _) = await Call("get_metadata", new() { ["document"] = TestProject.Scene2 });
        Assert.Contains("New źrenica", text, StringComparison.Ordinal);
        Assert.Contains("fresh trope ż", text, StringComparison.Ordinal);
        (text, _) = await Call("server_status");
        Assert.Contains("add_keywords", text, StringComparison.Ordinal);

        (text, isError) = await Call("undo_last_change");
        Assert.False(isError, text);
        (text, _) = await Call("get_metadata", new() { ["document"] = TestProject.Scene2 });
        Assert.DoesNotContain("fresh trope ż", text, StringComparison.Ordinal);
    }
}