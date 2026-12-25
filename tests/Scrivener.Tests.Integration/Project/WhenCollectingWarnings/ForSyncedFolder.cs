namespace Scrivener.Tests.Integration.Project.WhenCollectingWarnings;

public sealed class ForSyncedFolder : ProjectAccessTestBase
{
    [Test]
    public async Task ReportsUnknownFormatAndSync()
    {
        await Assert.That(Access().GetWarnings(Fixture.DirectoryPath)).IsEmpty();

        var synced = Path.Combine(Fixture.Root, "OneDrive - Personal", "P.scriv");
        Directory.CreateDirectory(synced);
        await Assert.That(Access().GetWarnings(synced).Count).IsEqualTo(2);
    }
}