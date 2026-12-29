namespace Scrivener.Tests.Integration.Project.WhenCollectingWarnings;

public sealed class ForSyncedFolder : ProjectAccessTestBase
{
    [Test]
    public async Task ReportsUnknownFormatAndSync()
    {
        await Assert.That(State().GetWarnings(Fixture.DirectoryPath)).IsEmpty();

        var synced = Path.Combine(Fixture.Root, "OneDrive - Personal", "P.scriv");
        Directory.CreateDirectory(synced);
        await Assert.That(State().GetWarnings(synced).Count).IsEqualTo(2);
    }
}