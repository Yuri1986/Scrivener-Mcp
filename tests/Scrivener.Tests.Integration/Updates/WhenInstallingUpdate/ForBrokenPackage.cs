using System.ComponentModel;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Mcp.Updates.Services;
using Scrivener.Tests.Common.Updates.Services;

namespace Scrivener.Tests.Integration.Updates.WhenInstallingUpdate;

public sealed class ForBrokenPackage : UpdateTestBase
{
    [Fact]
    public async Task LeavesOldVersion()
    {
        File.WriteAllText(PreviousExe, "0.9.0");
        GitHub.Add("1.1.0", corrupted: true);
        var updater = CreateUpdater();
        var release = await updater.FindAsync(Version("1.1.0"), Token);
        Assert.Contains("The checksum", (await Assert.ThrowsAsync<ScrivenerException>(() => updater.InstallAsync(release, Token))).Message, StringComparison.Ordinal);

        var good = FakeGitHub.Zip("1.1.0");
        await Fails(Installer(), [1, 2, 3]);
        await Fails(Installer(), FakeGitHub.Zip("1.1.0", "Other.exe"));
        await Fails(Installer(), FakeGitHub.Zip("1.0.5"));
        await Fails(Installer(_ => ""), good);
        await Fails(Installer(_ => throw new Win32Exception(4551)), good);
        // The file disappears right before the swap, e.g. because of an antivirus.
        await Assert.ThrowsAsync<FileNotFoundException>(() => Installer(file =>
        {
            File.Delete(file);
            return "1.1.0";
        }).InstallAsync(Version("1.1.0"), good, Token));

        AssertUnchanged();

        async Task Fails(UpdateInstaller installer, byte[] package)
        {
            await Assert.ThrowsAsync<ScrivenerException>(() => installer.InstallAsync(Version("1.1.0"), package, Token));
            AssertUnchanged();
        }

        void AssertUnchanged()
        {
            Assert.Equal("1.0.0", File.ReadAllText(Exe));
            Assert.Equal("0.9.0", File.ReadAllText(PreviousExe));
            Assert.Equal(3, Files().Length);
        }
    }
}