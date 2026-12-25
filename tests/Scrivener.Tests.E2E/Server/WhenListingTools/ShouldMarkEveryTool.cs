using TUnit.Assertions.Enums;
namespace Scrivener.Tests.E2E.Server.WhenListingTools;

public sealed class ShouldMarkEveryTool : ServerTestBase
{
    [Test]
    public async Task ReadOnlyOrDestructive()
    {
        var tools = await Client.ListToolsAsync(cancellationToken: TestContext.Current!.Execution.CancellationToken);

        await Assert.That(tools.Select(t => t.Name).Order(StringComparer.Ordinal)).IsEquivalentTo(ReadingTools.Concat(WritingTools).Order(StringComparer.Ordinal), CollectionOrdering.Matching);
        foreach (var t in tools)
        {
            await Assert.That(t.ProtocolTool.Annotations?.ReadOnlyHint).IsEqualTo(!WritingTools.Contains(t.Name));
            await Assert.That(t.ProtocolTool.Annotations?.DestructiveHint).IsEqualTo(WritingTools.Except(AdditiveTools).Contains(t.Name));
            await Assert.That(t.ProtocolTool.Annotations?.OpenWorldHint).IsFalse();
        }
    }
}