using Scrivener.Tests.Common.Updates.Services;

namespace Scrivener.Tests.Integration.Updates.WhenInstallingUpdate;

public sealed class ForNewVersion : UpdateTestBase
{
    [Fact]
    public async Task ReplacesOnlyExeAndKeepsPrevious()
    {
        GitHub.Add("1.1.0");
        var updater = CreateUpdater();

        var message = await updater.InstallAsync(await updater.FindAsync(Version("1.1.0"), Token), Token);

        Assert.Contains("Installed version 1.1.0", message, StringComparison.Ordinal);
        Assert.Equal("1.1.0", File.ReadAllText(Exe));
        Assert.Equal("1.0.0", File.ReadAllText(PreviousExe));
        Assert.Equal("the author's settings", File.ReadAllText(Path.Combine(Folder, "appsettings.json")));
        Assert.Equal(["ScrivenerMcp.exe", "ScrivenerMcp.previous.exe", "appsettings.json"], Files());

        // A second instance that does not know about it yet must not erase the previous version.
        Assert.Contains("already installed", await updater.InstallAsync(await updater.FindAsync(Version("1.1.0"), Token), Token), StringComparison.Ordinal);
        await Installer().InstallAsync(Version("1.1.0"), FakeGitHub.Zip("1.1.0"), Token);
        Assert.Equal("1.0.0", File.ReadAllText(PreviousExe));

        await Installer().InstallAsync(Version("1.2.0"), FakeGitHub.Zip("1.2.0"), Token);
        Assert.Equal("1.1.0", File.ReadAllText(PreviousExe));
        Assert.Equal(3, Files().Length);
    }
}