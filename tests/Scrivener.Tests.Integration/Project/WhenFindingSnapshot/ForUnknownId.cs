using Scrivener.Core.Common.Exceptions;

namespace Scrivener.Tests.Integration.Project.WhenFindingSnapshot;

public sealed class ForUnknownId : SnapshotTestBase
{
    [Theory]
    [InlineData("021E7A6D-B6AC-4B12-926C-90E27256A828/2020-01-01-00-00-00+0100")]
    [InlineData("021E7A6D-B6AC-4B12-926C-90E27256A828")]
    [InlineData("021E7A6D-B6AC-4B12-926C-90E27256A828/../index")]
    [InlineData("../../Files/2026-12-21-22-22-05+0100")]
    [InlineData("")]
    public void IsRejected(string id) =>
        Assert.Contains("list_snapshots", Assert.Throws<ScrivenerException>(() => Fixture.Open().FindSnapshot(id)).Message, StringComparison.Ordinal);
}