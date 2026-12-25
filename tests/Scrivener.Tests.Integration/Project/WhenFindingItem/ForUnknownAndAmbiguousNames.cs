using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project.WhenFindingItem;

public sealed class ForUnknownAndAmbiguousNames : ProjectTestBase
{
    [Test]
    public async Task AreClearErrors()
    {
        File.WriteAllText(Fixture.ScrivxPath, File.ReadAllText(Fixture.ScrivxPath).Replace("Scena 4: Pusta", "Scena 3a: Wspomnienie", StringComparison.Ordinal));
        var project = Fixture.Open();

        await Assert.That(Assert.Throws<ScrivenerException>(() => project.Find("missing")).Message).Contains("not found");
        await Assert.That(Assert.Throws<ScrivenerException>(() => project.Find("scena 3A: wspomnienie")).Message).Contains(TestProject.Scene3A);
    }
}