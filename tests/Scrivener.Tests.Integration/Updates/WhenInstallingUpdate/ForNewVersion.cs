using Scrivener.Tests.Common.Updates.Services;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Updates.WhenInstallingUpdate;

public sealed class ForNewVersion : UpdateTestBase
{
    [Test]
    public async Task ReplacesOnlyExeAndKeepsPrevious()
    {
        GitHub.Add("1.1.0");
        var updater = CreateUpdater();

        var message = await updater.InstallAsync(await updater.FindAsync(Version("1.1.0"), Token), Token);

        await Assert.That(message).Contains("Installed version 1.1.0");
        await Assert.That(File.ReadAllText(Exe)).IsEqualTo("1.1.0");
        await Assert.That(File.ReadAllText(PreviousExe)).IsEqualTo("1.0.0");
        await Assert.That(File.ReadAllText(Path.Combine(Folder, "appsettings.json"))).IsEqualTo("the author's settings");
        await Assert.That(Files()).IsEquivalentTo(["ScrivenerMcp.exe", "ScrivenerMcp.previous.exe", "appsettings.json"], CollectionOrdering.Matching);

        // A second instance that does not know about it yet must not erase the previous version.
        await Assert.That(await updater.InstallAsync(await updater.FindAsync(Version("1.1.0"), Token), Token)).Contains("already installed");
        await Installer().InstallAsync(Version("1.1.0"), FakeGitHub.Zip("1.1.0"), Token);
        await Assert.That(File.ReadAllText(PreviousExe)).IsEqualTo("1.0.0");

        await Installer().InstallAsync(Version("1.2.0"), FakeGitHub.Zip("1.2.0"), Token);
        await Assert.That(File.ReadAllText(PreviousExe)).IsEqualTo("1.1.0");
        await Assert.That(Files().Length).IsEqualTo(3);
    }
}