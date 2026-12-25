using ModelContextProtocol.Protocol;

namespace Scrivener.Tests.E2E.Server.WhenListingTools;

public sealed class ForUpdatesTurnedOn : ServerTestBase
{
    [Fact]
    public async Task OffersTheUpdateTool()
    {
        await using var updating = await Connect(checkForUpdates: true, PublishedExe);
        var tools = await updating.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken);

        var tool = Assert.Single(tools, t => t.Name == "install_update");
        Assert.True(tool.ProtocolTool.Annotations?.DestructiveHint);
        Assert.False(tool.ProtocolTool.Annotations?.ReadOnlyHint);
        Assert.True(tool.ProtocolTool.Annotations?.OpenWorldHint);
        Assert.Equal(ReadingTools.Length + WritingTools.Length + 1, tools.Count);

        var refused = await updating.CallToolAsync(
            "install_update", new Dictionary<string, object?> { ["version"] = "newest" }, cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(refused.IsError);
        Assert.Contains("is not a version number", refused.Content.OfType<TextContentBlock>().Single().Text, StringComparison.Ordinal);

        var status = await updating.CallToolAsync("server_status", cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotEqual(true, status.IsError);
        Assert.DoesNotContain("secret", status.Content.OfType<TextContentBlock>().Single().Text, StringComparison.Ordinal);
    }
}