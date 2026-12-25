using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project.WhenFindingItem;

public sealed class ForUnknownAndAmbiguousNames : ProjectTestBase
{
    [Fact]
    public void AreClearErrors()
    {
        File.WriteAllText(Fixture.ScrivxPath, File.ReadAllText(Fixture.ScrivxPath).Replace("Scena 4: Pusta", "Scena 3a: Wspomnienie", StringComparison.Ordinal));
        var project = Fixture.Open();

        Assert.Contains("not found", Assert.Throws<ScrivenerException>(() => project.Find("missing")).Message, StringComparison.Ordinal);
        Assert.Contains(TestProject.Scene3A, Assert.Throws<ScrivenerException>(() => project.Find("scena 3A: wspomnienie")).Message, StringComparison.Ordinal);
    }
}