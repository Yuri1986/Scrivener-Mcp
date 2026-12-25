using Scrivener.Tests.Common.IO.Services;
namespace Scrivener.Tests.Integration.Project.WhenCheckingIntegrity;

public sealed class ShouldChangeNothing : IntegrityCheckTestBase
{
    [Test]
    public async Task OnDisk()
    {
        var before = FolderState.Of(Fixture.DirectoryPath);

        Check();

        await Assert.That(FolderState.Of(Fixture.DirectoryPath)).IsEquivalentTo(before);
    }
}