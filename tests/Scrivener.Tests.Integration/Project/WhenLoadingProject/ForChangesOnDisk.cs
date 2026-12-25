using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project.WhenLoadingProject;

public sealed class ForChangesOnDisk : ProjectTestBase
{
    [Fact]
    public void AreVisibleWithoutReopening()
    {
        var project = Fixture.Open();
        var scene = project.Find(TestProject.Scene1);
        Assert.StartsWith("Ala", project.ReadSynopsis(scene), StringComparison.Ordinal);

        File.WriteAllText(Fixture.DataFile(TestProject.Scene1, "synopsis.txt"), "Changed źrenica");
        File.WriteAllText(Fixture.ScrivxPath, File.ReadAllText(Fixture.ScrivxPath).Replace("Scena 1: Żółta łódź", "Scena 1: New title ł", StringComparison.Ordinal));

        Assert.Equal("Changed źrenica", project.ReadSynopsis(scene));
        Assert.Equal("Scena 1: New title ł", project.Find(TestProject.Scene1).Title);
    }
}