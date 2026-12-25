using Scrivener.Tests.Common.IO.Services;
namespace Scrivener.Tests.Integration.Project.WhenCheckingIntegrity;

public sealed class ShouldChangeNothing : IntegrityCheckTestBase
{
    [Fact]
    public void OnDisk()
    {
        var before = FolderState.Of(Fixture.DirectoryPath);

        Check();

        Assert.Equal(before, FolderState.Of(Fixture.DirectoryPath));
    }
}