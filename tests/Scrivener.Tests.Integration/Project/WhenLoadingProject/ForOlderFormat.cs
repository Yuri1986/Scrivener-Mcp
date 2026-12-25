using Scrivener.Core.Common.Exceptions;

namespace Scrivener.Tests.Integration.Project.WhenLoadingProject;

public sealed class ForOlderFormat : ProjectTestBase
{
    [Fact]
    public void IsRefusedInsteadOfLookingEmpty()
    {
        var data = Path.Combine(Fixture.DirectoryPath, "Files", "Data");
        Directory.CreateDirectory(Path.Combine(Fixture.DirectoryPath, "Files", "Docs"));
        Fixture.Open(); // a leftover Docs folder next to Data does not matter

        Directory.Delete(data, recursive: true);

        Assert.Contains("older than Scrivener 3", Assert.Throws<ScrivenerException>(Fixture.Open).Message, StringComparison.Ordinal);
    }
}