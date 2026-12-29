using ModelContextProtocol.Protocol;

using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.E2E.Server.WhenCallingWriteTools;

public sealed class ForManuscript : ServerTestBase
{
    private static readonly Dictionary<string, object?> Change = new() { ["document"] = TestProject.Scene1, ["find"] = "łodzią", ["replace"] = "tratwą" };

    [Test]
    public async Task WritesAllowedWithoutTheSetting_IsRefused()
    {
        var (text, isError) = await Call("edit_manuscript", Change);

        await Assert.That(isError).IsTrue();
        await Assert.That(text).Contains("AllowManuscriptEdits=false");
        await Assert.That((await Call("server_status")).Text).Contains("\"allowManuscriptEdits\":false");
        await Assert.That((await Call("read_document", new() { ["document"] = TestProject.Scene1 })).Text).Contains("**łodzią**");
    }

    [Test]
    public async Task WithTheSetting_IsEditedAndUndone()
    {
        await using var client = await Connect(checkForUpdates: false, PublishedExe, allowManuscriptEdits: true);

        await Assert.That(await Text("edit_manuscript", Change)).Contains("**tratwą**");
        await Assert.That(await Text("server_status")).Contains("\"allowManuscriptEdits\":true");
        await Text("undo_last_change");
        await Assert.That(await Text("read_document", new() { ["document"] = TestProject.Scene1 })).Contains("**łodzią**");

        async Task<string> Text(string tool, Dictionary<string, object?>? arguments = null)
        {
            var result = await client.CallToolAsync(tool, arguments, cancellationToken: TestContext.Current!.Execution.CancellationToken);
            var text = string.Concat(result.Content.OfType<TextContentBlock>().Select(c => c.Text));
            await Assert.That(result.IsError == true).IsFalse().Because(text);
            return text;
        }
    }
}