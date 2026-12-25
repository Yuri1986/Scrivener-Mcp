using Scrivener.Core.Common.Exceptions;

namespace Scrivener.Tests.Integration.Project.WhenLoadingProject;

public sealed class ForOlderFormat : ProjectTestBase
{
    [Test]
    public async Task IsRefusedInsteadOfLookingEmpty()
    {
        var data = Path.Combine(Fixture.DirectoryPath, "Files", "Data");
        Directory.CreateDirectory(Path.Combine(Fixture.DirectoryPath, "Files", "Docs"));
        Fixture.Open(); // a leftover Docs folder next to Data does not matter

        Directory.Delete(data, recursive: true);

        await Assert.That(Assert.Throws<ScrivenerException>(() => Fixture.Open()).Message).Contains("older than Scrivener 3");
    }
}