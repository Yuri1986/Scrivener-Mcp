using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project.WhenReadingDocument;

public sealed class ForUnsafeItemId : ProjectTestBase
{
    [Test]
    public async Task NeverBecomesPath()
    {
        File.WriteAllText(Path.Combine(Fixture.DirectoryPath, "synopsis.txt"), "outside Data");
        File.WriteAllText(Fixture.ScrivxPath, File.ReadAllText(Fixture.ScrivxPath).Replace(TestProject.Scene3A, "../..", StringComparison.Ordinal));
        var project = Fixture.Open();

        await Assert.That(project.ReadSynopsis(project.Find("Scena 3a: Wspomnienie"))).IsEqualTo("");
    }
}