namespace Scrivener.Tests.Integration.Project.WhenCheckingIntegrity;

public sealed class ShouldChangeNothing : IntegrityCheckTestBase
{
    [Fact]
    public void OnDisk()
    {
        var before = State();
        Check();
        Assert.Equal(before, State());

        Dictionary<string, DateTime> State() => Directory.EnumerateFileSystemEntries(Fixture.DirectoryPath, "*", SearchOption.AllDirectories)
            .ToDictionary(f => f, File.GetLastWriteTimeUtc);
    }
}