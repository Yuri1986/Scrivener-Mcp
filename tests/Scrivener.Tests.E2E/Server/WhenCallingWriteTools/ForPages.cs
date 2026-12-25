using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.E2E.Server.WhenCallingWriteTools;

public sealed class ForPages : ServerTestBase
{
    [Fact]
    public async Task AreCreatedAndUpdatedOnlyInServerFolder()
    {
        var (text, isError) = await Call("create_page", new() { ["title"] = "Postać: Żaneta", ["content"] = "# Żaneta\n\n> quote" });
        Assert.False(isError, text);
        Assert.Contains("Claude Folder/Postać: Żaneta", text, StringComparison.Ordinal);
        (text, isError) = await Call("update_page", new() { ["document"] = "Postać: Żaneta", ["content"] = "Second version" });
        Assert.False(isError, text);
        (text, _) = await Call("read_document", new() { ["document"] = "Postać: Żaneta" });
        Assert.Contains("Second version", text, StringComparison.Ordinal);

        (text, isError) = await Call("update_page", new() { ["document"] = TestProject.Scene1, ["content"] = "x", ["overwrite"] = true });
        Assert.True(isError);
        Assert.Contains("in the manuscript", text, StringComparison.Ordinal);
    }
}