using ModelContextProtocol.Protocol;

namespace Scrivener.Tests.E2E.Server.WhenListingTools;

public sealed class ForUpdatesTurnedOn : ServerTestBase
{
    [Test]
    public async Task OffersTheUpdateTool()
    {
        await using var updating = await Connect(checkForUpdates: true, PublishedExe);
        var tools = await updating.ListToolsAsync(cancellationToken: TestContext.Current!.Execution.CancellationToken);

        var tool = tools.Single(t => t.Name == "install_update");
        await Assert.That(tool.ProtocolTool.Annotations?.DestructiveHint).IsTrue();
        await Assert.That(tool.ProtocolTool.Annotations?.ReadOnlyHint).IsFalse();
        await Assert.That(tool.ProtocolTool.Annotations?.OpenWorldHint).IsTrue();
        await Assert.That(tools.Count).IsEqualTo(ReadingTools.Length + WritingTools.Length + 1);

        var refused = await updating.CallToolAsync(
            "install_update", new Dictionary<string, object?> { ["version"] = "newest" }, cancellationToken: TestContext.Current!.Execution.CancellationToken);
        await Assert.That(refused.IsError).IsTrue();
        await Assert.That(refused.Content.OfType<TextContentBlock>().Single().Text).Contains("is not a version number");

        var status = await updating.CallToolAsync("server_status", cancellationToken: TestContext.Current!.Execution.CancellationToken);
        await Assert.That(status.IsError).IsNotEqualTo(true);
        await Assert.That(status.Content.OfType<TextContentBlock>().Single().Text).DoesNotContain("secret");
    }
}