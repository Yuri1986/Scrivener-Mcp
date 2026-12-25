using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project.WhenLoadingProject;

public sealed class ForChangesOnDisk : ProjectTestBase
{
    [Test]
    public async Task AreVisibleWithoutReopening()
    {
        var project = Fixture.Open();
        var scene = project.Find(TestProject.Scene1);
        await Assert.That(project.ReadSynopsis(scene)).StartsWith("Ala");

        File.WriteAllText(Fixture.DataFile(TestProject.Scene1, "synopsis.txt"), "Changed źrenica");
        File.WriteAllText(Fixture.ScrivxPath, File.ReadAllText(Fixture.ScrivxPath).Replace("Scena 1: Żółta łódź", "Scena 1: New title ł", StringComparison.Ordinal));

        await Assert.That(project.ReadSynopsis(scene)).IsEqualTo("Changed źrenica");
        await Assert.That(project.Find(TestProject.Scene1).Title).IsEqualTo("Scena 1: New title ł");
    }
}