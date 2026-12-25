using System.Diagnostics;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Mcp.Updates.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Updates.Services;

using TUnit.Core.Enums;

namespace Scrivener.Tests.Integration.Updates.WhenInstallingUpdate;

public sealed class ForLockedFiles : UpdateTestBase
{
    [Test]
    [RunOn(OS.Windows)]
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
            await Assert.That(File.ReadAllText(Exe)).IsEqualTo("1.0.0");

            await Installer().InstallAsync(Version("1.1.0"), FakeGitHub.Zip("1.1.0"), Token);
            await Assert.That(File.ReadAllText(Exe)).IsEqualTo("1.1.0");
        }
        finally
        {
            held?.Dispose();
        }

        // The next update deletes the remains.
        await Installer().InstallAsync(Version("1.2.0"), FakeGitHub.Zip("1.2.0"), Token);
        await Assert.That(Files().Length).IsEqualTo(3);
    }

    [Test]
    [RunOn(OS.Windows)]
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
                await new UpdateInstaller(Exe, _ => null, (_, _) => Task.FromResult(version), TestParts.Retry, TestParts.FileSystem)
                    .InstallAsync(Version(version), FakeGitHub.Zip(version), Token);
                await Assert.That(File.ReadAllText(Exe)).IsEqualTo(version);
                foreach (var p in running)
                {
                    await Assert.That(p.HasExited).IsFalse();
                }
                File.Copy(ping, Exe, overwrite: true);
            }

            await Assert.That(File.Exists(PreviousExe)).IsTrue();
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