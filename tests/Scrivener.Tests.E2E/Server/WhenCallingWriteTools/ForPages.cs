using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.E2E.Server.WhenCallingWriteTools;

public sealed class ForPages : ServerTestBase
{
    [Test]
    public async Task AreCreatedAndUpdatedOnlyInServerFolder()
    {
        var (text, isError) = await Call("create_page", new() { ["title"] = "Postać: Żaneta", ["content"] = "# Żaneta\n\n> quote" });
        await Assert.That(isError).IsFalse().Because(text);
        await Assert.That(text).Contains("Claude Folder/Postać: Żaneta");
        (text, isError) = await Call("update_page", new() { ["document"] = "Postać: Żaneta", ["content"] = "Second version" });
        await Assert.That(isError).IsFalse().Because(text);
        (text, _) = await Call("read_document", new() { ["document"] = "Postać: Żaneta" });
        await Assert.That(text).Contains("Second version");

        (text, isError) = await Call("update_page", new() { ["document"] = TestProject.Scene1, ["content"] = "x", ["overwrite"] = true });
        await Assert.That(isError).IsTrue();
        await Assert.That(text).Contains("in the manuscript");
    }
}