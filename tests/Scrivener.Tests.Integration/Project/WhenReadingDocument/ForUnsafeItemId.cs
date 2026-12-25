using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project.WhenReadingDocument;

public sealed class ForUnsafeItemId : ProjectTestBase
{
    [Fact]
    public void NeverBecomesPath()
    {
        File.WriteAllText(Path.Combine(Fixture.DirectoryPath, "synopsis.txt"), "outside Data");
        File.WriteAllText(Fixture.ScrivxPath, File.ReadAllText(Fixture.ScrivxPath).Replace(TestProject.Scene3A, "../..", StringComparison.Ordinal));
        var project = Fixture.Open();

        Assert.Equal("", project.ReadSynopsis(project.Find("Scena 3a: Wspomnienie")));
    }
}