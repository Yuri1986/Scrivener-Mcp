namespace Scrivener.Tests.E2E.Server.WhenListingTools;

public sealed class ShouldMarkEveryTool : ServerTestBase
{
    [Fact]
    public async Task ReadOnlyOrDestructive()
    {
        var tools = await Client.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(ReadingTools.Concat(WritingTools).Order(StringComparer.Ordinal), tools.Select(t => t.Name).Order(StringComparer.Ordinal));
        Assert.All(tools, t =>
        {
            Assert.Equal(!WritingTools.Contains(t.Name), t.ProtocolTool.Annotations?.ReadOnlyHint);
            Assert.Equal(WritingTools.Except(AdditiveTools).Contains(t.Name), t.ProtocolTool.Annotations?.DestructiveHint);
            Assert.False(t.ProtocolTool.Annotations?.OpenWorldHint);
        });
    }
}