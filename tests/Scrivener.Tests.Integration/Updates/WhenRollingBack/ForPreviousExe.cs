using Scrivener.Core.Common.Exceptions;

namespace Scrivener.Tests.Integration.Updates.WhenRollingBack;

public sealed class ForPreviousExe : UpdateTestBase
{
    [Test]
    public async Task SwapsVersionsAlsoWhenRunFromIt()
    {
        Assert.Throws<ScrivenerException>(() => Installer().Rollback());
        File.WriteAllText(PreviousExe, "0.9.0");

        Installer(path: PreviousExe).Rollback();
        await Assert.That(File.ReadAllText(Exe)).IsEqualTo("0.9.0");
        await Assert.That(File.ReadAllText(PreviousExe)).IsEqualTo("1.0.0");

        Installer().Rollback();
        await Assert.That(File.ReadAllText(Exe)).IsEqualTo("1.0.0");

        // An update interrupted between the two renames.
        File.Delete(Exe);
        Installer(path: PreviousExe).Rollback();
        await Assert.That(File.ReadAllText(Exe)).IsEqualTo("0.9.0");
    }
}