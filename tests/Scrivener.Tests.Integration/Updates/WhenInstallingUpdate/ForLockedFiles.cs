using System.Diagnostics;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Mcp.Updates.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Platform.Services;
using Scrivener.Tests.Common.Updates.Services;

namespace Scrivener.Tests.Integration.Updates.WhenInstallingUpdate;

public sealed class ForLockedFiles : UpdateTestBase
{
    [WindowsOnlyFact]
    public async Task WorksWhileFailedAttemptIsStillLocked()
    {
        FileStream? held = null;
        try
        {
            await Assert.ThrowsAsync<ScrivenerException>(() => Installer(file =>
            {
                held = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);
                return "";
            }).InstallAsync(Version("1.1.0"), FakeGitHub.Zip("1.1.0"), Token));
            Assert.Equal("1.0.0", File.ReadAllText(Exe));

            await Installer().InstallAsync(Version("1.1.0"), FakeGitHub.Zip("1.1.0"), Token);
            Assert.Equal("1.1.0", File.ReadAllText(Exe));
        }
        finally
        {
            held?.Dispose();
        }

        // The next update deletes the remains.
        await Installer().InstallAsync(Version("1.2.0"), FakeGitHub.Zip("1.2.0"), Token);
        Assert.Equal(3, Files().Length);
    }

    [WindowsOnlyFact]
    public async Task ReplacesRunningExe()
    {
        var ping = Path.Combine(Environment.SystemDirectory, "PING.EXE");
        File.Copy(ping, Exe, overwrite: true);
        var running = new List<Process>();
        try
        {
            // Two updates without a restart: the previous version is then running too and cannot be deleted.
            foreach (var version in new[] { "1.1.0", "1.2.0" })
            {
                running.Add(Process.Start(new ProcessStartInfo(Exe, "-n 60 127.0.0.1") { CreateNoWindow = true })!);
                await new UpdateInstaller(Exe, _ => null, (_, _) => Task.FromResult(version), TestParts.Retry)
                    .InstallAsync(Version(version), FakeGitHub.Zip(version), Token);
                Assert.Equal(version, File.ReadAllText(Exe));
                Assert.All(running, p => Assert.False(p.HasExited));
                File.Copy(ping, Exe, overwrite: true);
            }

            Assert.True(File.Exists(PreviousExe));
        }
        finally
        {
            foreach (var process in running)
            {
                process.Kill();
                await process.WaitForExitAsync(CancellationToken.None);
                process.Dispose();
            }
        }
    }
}