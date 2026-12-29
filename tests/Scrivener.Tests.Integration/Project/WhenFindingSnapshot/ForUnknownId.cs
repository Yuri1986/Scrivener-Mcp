using Scrivener.Core.Common.Exceptions;

namespace Scrivener.Tests.Integration.Project.WhenFindingSnapshot;

public sealed class ForUnknownId : ProjectTestBase
{
    [Test]
    [Arguments("021E7A6D-B6AC-4B12-926C-90E27256A828/2020-01-01-00-00-00+0100")]
    [Arguments("021E7A6D-B6AC-4B12-926C-90E27256A828")]
    [Arguments("021E7A6D-B6AC-4B12-926C-90E27256A828/../index")]
    [Arguments("../../Files/2026-12-21-22-22-05+0100")]
    [Arguments("")]
    public async Task IsRejected(string id) =>
        await Assert.That(Assert.Throws<ScrivenerException>(() => Fixture.Open().Snapshots.Find(id)).Message).Contains("list_snapshots");
}