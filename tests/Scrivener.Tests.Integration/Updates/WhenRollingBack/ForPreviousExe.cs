using Scrivener.Core.Common.Exceptions;

namespace Scrivener.Tests.Integration.Updates.WhenRollingBack;

public sealed class ForPreviousExe : UpdateTestBase
{
    [Fact]
    public void SwapsVersionsAlsoWhenRunFromIt()
    {
        Assert.Throws<ScrivenerException>(() => Installer().Rollback());
        File.WriteAllText(PreviousExe, "0.9.0");

        Installer(path: PreviousExe).Rollback();
        Assert.Equal("0.9.0", File.ReadAllText(Exe));
        Assert.Equal("1.0.0", File.ReadAllText(PreviousExe));

        Installer().Rollback();
        Assert.Equal("1.0.0", File.ReadAllText(Exe));

        // An update interrupted between the two renames.
        File.Delete(Exe);
        Installer(path: PreviousExe).Rollback();
        Assert.Equal("0.9.0", File.ReadAllText(Exe));
    }
}