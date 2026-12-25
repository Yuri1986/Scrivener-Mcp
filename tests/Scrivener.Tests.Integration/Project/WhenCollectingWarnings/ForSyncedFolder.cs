namespace Scrivener.Tests.Integration.Project.WhenCollectingWarnings;

public sealed class ForSyncedFolder : ProjectAccessTestBase
{
    [Fact]
    public void ReportsUnknownFormatAndSync()
    {
        Assert.Empty(Access().GetWarnings(Fixture.DirectoryPath));

        var synced = Path.Combine(Fixture.Root, "OneDrive - Personal", "P.scriv");
        Directory.CreateDirectory(synced);
        Assert.Equal(2, Access().GetWarnings(synced).Count);
    }
}