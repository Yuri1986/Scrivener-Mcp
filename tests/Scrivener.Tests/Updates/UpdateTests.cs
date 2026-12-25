using System.ComponentModel;
using System.Diagnostics;
using System.Net;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using ModelContextProtocol;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.IO.Services;
using Scrivener.Mcp.Tools.Services;
using Scrivener.Mcp.Updates.Abstractions;
using Scrivener.Mcp.Updates.Models;
using Scrivener.Mcp.Updates.Services;
using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Updates;

public sealed class UpdateTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("scrivener mcp łódź ").FullName;
    private readonly FakeGitHub _gitHub = new();

    private string Exe => Path.Combine(_directory, "ScrivenerMcp.exe");

    private string PreviousExe => Path.Combine(_directory, "ScrivenerMcp.previous.exe");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public UpdateTests()
    {
        File.WriteAllText(Exe, "1.0.0");
        File.WriteAllText(Path.Combine(_directory, "appsettings.json"), "the author's settings");
    }

    public void Dispose()
    {
        _gitHub.Dispose();
        // Windows holds the exe file for a moment after the process ends.
        AtomicFileWriter.Retry(() => Directory.Delete(_directory, recursive: true));
    }

    private static ReleaseVersion Version(string text) => ReleaseVersion.Parse(text);

    private UpdateInstaller Installer(Func<string, string>? run = null, string? path = null) => new(
        path ?? Exe, file => ReleaseVersion.TryParse(File.ReadAllText(file)), (file, _) => Task.FromResult((run ?? File.ReadAllText)(file)));

    private Updater CreateUpdater(string running = "1.0.0", string? token = null) =>
        new(new GitHubReleases(token, new HttpClient(_gitHub, disposeHandler: false)), () => Installer(), Version(running));

    private string[] Files() => [.. Directory.GetFiles(_directory).Select(f => Path.GetFileName(f)).Order(StringComparer.Ordinal)];

    [Fact]
    public void Versions_AreOrderedLikeReleases()
    {
        string[] ordered = ["0.9.9", "1.0.0-dev.2", "1.0.0-dev.10", "1.0.0-rc.1", "1.0.0", "1.0.1-dev.1", "1.2.0", "1.10.0"];

        Assert.Equal(ordered, ordered.Reverse().Select(Version).Order().Select(v => v.ToString()));
        Assert.True(Version("0.0.0").IsNewerThan(new ReleaseVersion(0, 0, 0, ReleaseKind.Local, 0)));
        Assert.Equal(Version("1.2.0"), ReleaseVersion.TryParse("v1.2.0+abcdef"));
    }

    [Theory]
    [InlineData("0.0.0-local")]
    [InlineData("1.0")]
    [InlineData("1.0.0-beta.1")]
    [InlineData("1.0.0/../2.0.0")]
    [InlineData("99999999999.0.0")]
    [InlineData(null)]
    public void Versions_OtherTextIsRejected(string? text) => Assert.Null(ReleaseVersion.TryParse(text));

    [Fact]
    public async Task Latest_DependsOnChannelAndSkipsUnusableReleases()
    {
        _gitHub.Add("1.1.0").Add("1.2.0-rc.1").Add("1.2.0-dev.7").Add("1.3.0-dev.1").Add("1.0.0")
            .Add("3.0.0", draft: true).Add("4.0.0", complete: false).Add("5.0.0", prerelease: true);
        var updater = CreateUpdater();

        Assert.Equal("1.1.0", (await updater.FindLatestAsync(ReleaseKind.Stable, Token))?.Version.ToString());
        Assert.Equal("1.2.0-rc.1", (await updater.FindLatestAsync(ReleaseKind.Rc, Token))?.Version.ToString());
        Assert.Equal("1.3.0-dev.1", (await updater.FindLatestAsync(ReleaseKind.Dev, Token))?.Version.ToString());
        await Assert.ThrowsAsync<ScrivenerException>(() => updater.FindAsync(Version("4.0.0"), Token));
        Assert.Throws<ScrivenerException>(() => ReleaseVersion.ParseChannel("nightly"));
    }

    [Fact]
    public async Task Install_ReplacesOnlyExeAndKeepsPrevious()
    {
        _gitHub.Add("1.1.0");
        var updater = CreateUpdater();

        var message = await updater.InstallAsync(await updater.FindAsync(Version("1.1.0"), Token), Token);

        Assert.Contains("Installed version 1.1.0", message, StringComparison.Ordinal);
        Assert.Equal("1.1.0", File.ReadAllText(Exe));
        Assert.Equal("1.0.0", File.ReadAllText(PreviousExe));
        Assert.Equal("the author's settings", File.ReadAllText(Path.Combine(_directory, "appsettings.json")));
        Assert.Equal(["ScrivenerMcp.exe", "ScrivenerMcp.previous.exe", "appsettings.json"], Files());

        // A second instance that does not know about it yet must not erase the previous version.
        Assert.Contains("already installed", await updater.InstallAsync(await updater.FindAsync(Version("1.1.0"), Token), Token), StringComparison.Ordinal);
        await Installer().InstallAsync(Version("1.1.0"), FakeGitHub.Zip("1.1.0"), Token);
        Assert.Equal("1.0.0", File.ReadAllText(PreviousExe));

        await Installer().InstallAsync(Version("1.2.0"), FakeGitHub.Zip("1.2.0"), Token);
        Assert.Equal("1.1.0", File.ReadAllText(PreviousExe));
        Assert.Equal(3, Files().Length);
    }

    [Fact]
    public async Task Install_FailureLeavesOldVersion()
    {
        File.WriteAllText(PreviousExe, "0.9.0");
        _gitHub.Add("1.1.0", corrupted: true);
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

    [WindowsOnlyFact]
    public async Task Install_WorksWhileFailedAttemptIsStillLocked()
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

    [Fact]
    public async Task Install_RefusesWhileAnotherIsRunning()
    {
        await Installer(file =>
        {
            Assert.Throws<ScrivenerException>(() => Installer().Rollback());
            return File.ReadAllText(file);
        }).InstallAsync(Version("1.1.0"), FakeGitHub.Zip("1.1.0"), Token);

        Assert.Equal("1.1.0", File.ReadAllText(Exe));
    }

    [Fact]
    public void Rollback_SwapsVersionsAlsoWhenRunFromPreviousExe()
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

    [WindowsOnlyFact]
    public async Task Install_ReplacesRunningExeOnWindows()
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
                await new UpdateInstaller(Exe, _ => null, (_, _) => Task.FromResult(version))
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

    [Fact]
    public async Task Token_IsSentButNeverShown()
    {
        const string secret = "github_pat_secret";
        _gitHub.Add("1.1.0");
        await CreateUpdater(token: $" {secret}\n").FindLatestAsync(ReleaseKind.Stable, Token);
        Assert.Equal($"Bearer {secret}", Assert.Single(_gitHub.Requests).Authorization);

        foreach (var status in new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden, HttpStatusCode.NotFound, HttpStatusCode.BadGateway })
        {
            _gitHub.Status = status;
            var error = await Assert.ThrowsAsync<ScrivenerException>(() => CreateUpdater(token: secret).FindLatestAsync(ReleaseKind.Stable, Token));
            Assert.DoesNotContain(secret, error.ToString(), StringComparison.Ordinal);
        }

        var invalid = await Assert.ThrowsAsync<ScrivenerException>(() => CreateUpdater(token: "secret\nż").FindLatestAsync(ReleaseKind.Stable, Token));
        Assert.DoesNotContain("secret", invalid.ToString(), StringComparison.Ordinal);

        _gitHub.Status = HttpStatusCode.NotFound;
        var anonymous = await Assert.ThrowsAsync<ScrivenerException>(() => CreateUpdater().FindLatestAsync(ReleaseKind.Stable, Token));
        Assert.Contains("GitHubToken is needed", anonymous.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Monitor_OffersNewVersionOncePerCheck()
    {
        _gitHub.Add("1.1.0", body: "## Changes\n\n- Something new (#1)\n\n## Installation\n\nUnpack the zip").Add("1.2.0-rc.1");
        var updater = CreateUpdater();
        using var monitor = new UpdateMonitor(updater, Options.Create(new ServerOptions()), NullLogger<UpdateMonitor>.Instance);
        Assert.Null(monitor.TakeNotice());

        await monitor.CheckAsync(Token);
        var notice = monitor.TakeNotice();
        Assert.Contains("1.1.0 (running: 1.0.0)", notice, StringComparison.Ordinal);
        Assert.Contains("Something new (#1)", notice, StringComparison.Ordinal);
        Assert.DoesNotContain("Unpack", notice, StringComparison.Ordinal);
        Assert.Null(monitor.TakeNotice());
        Assert.NotNull(monitor.Notice);

        // After an installation (until the restart) and after a rollback there is nothing to offer.
        await updater.InstallAsync(await updater.FindAsync(Version("1.1.0"), Token), Token);
        Assert.Null(monitor.Notice);
        Assert.Contains("1.1.0 is already installed", monitor.Status, StringComparison.Ordinal);
        updater.Rollback();
        Assert.Null(monitor.Notice);
        Assert.Null(monitor.Status);
    }

    [Fact]
    public async Task Monitor_KeepsReasonOfFailedCheckUntilNextSuccess()
    {
        _gitHub.Add("1.1.0");
        using var monitor = new UpdateMonitor(CreateUpdater(), Options.Create(new ServerOptions()), NullLogger<UpdateMonitor>.Instance);
        Assert.Null(monitor.Failure);

        _gitHub.Status = HttpStatusCode.NotFound;
        await Assert.ThrowsAsync<ScrivenerException>(() => monitor.CheckAsync(Token));
        Assert.Contains("GitHubToken", monitor.Failure, StringComparison.Ordinal);
        Assert.Null(monitor.Notice);

        _gitHub.Status = HttpStatusCode.OK;
        await monitor.CheckAsync(Token);
        Assert.Null(monitor.Failure);
        Assert.NotNull(monitor.Notice);
    }

    [Theory]
    [InlineData("1.2.0-rc.1", "outside the")]
    [InlineData("0.9.0", "is not newer")]
    [InlineData("1.0.0", "is not newer")]
    [InlineData("latest", "is not a version number")]
    [InlineData("7.0.0", "There is no release")]
    public async Task InstallTool_RefusesOtherVersions(string version, string expected)
    {
        _gitHub.Add("1.2.0-rc.1").Add("0.9.0").Add("1.0.0").Add("1.1.0");
        var tool = new UpdateTools(CreateUpdater(), Options.Create(new ServerOptions()));

        Assert.Contains(expected, (await Assert.ThrowsAsync<McpException>(() => tool.InstallUpdate(version, Token))).Message, StringComparison.Ordinal);
        Assert.Equal("1.0.0", File.ReadAllText(Exe));

        Assert.Contains("Installed", await tool.InstallUpdate("1.1.0", Token), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Command_UpdatesAndRollsBackRegardlessOfSettings()
    {
        _gitHub.Add("1.1.0").Add("1.2.0-rc.1");
        var channel = "stable";

        Assert.Equal((0, "1.0.0"), (await Run("update", "--check"), File.ReadAllText(Exe)));
        Assert.Equal((0, "1.1.0"), (await Run("update"), File.ReadAllText(Exe)));
        Assert.Equal((0, "1.0.0"), (await Run("rollback"), File.ReadAllText(Exe)));
        Assert.Equal((0, "1.2.0-rc.1"), (await Run("update", "--channel", "rc"), File.ReadAllText(Exe)));
        Assert.Equal((0, "1.0.0"), (await Run("rollback"), File.ReadAllText(Exe)));
        channel = "rc";
        Assert.Equal((0, "1.2.0-rc.1"), (await Run("update"), File.ReadAllText(Exe)));
        Assert.Equal((0, "1.1.0"), (await Run("update", "1.1.0"), File.ReadAllText(Exe)));
        Assert.Equal(1, await Run("update", "2.0.0"));
        Assert.Equal(1, await Run("update", "--channel", "nightly"));
        Assert.Equal(2, await Run("update", "--channel"));
        Assert.Equal(2, await Run("update", "1.1.0", "--channel", "rc"));
        Assert.Equal("1.1.0", File.ReadAllText(Exe));

        async Task<int> Run(params string[] args)
        {
            var command = new UpdateCommand(
                args, new FixedUpdateSettings(new ServerOptions { UpdateChannel = channel }), new TestUpdaterFactory(token => CreateUpdater(token: token)), new NoPreload());
            Assert.True(command.IsRequested);
            return await command.RunAsync(TextWriter.Null, Token);
        }
    }

    [Fact]
    public void Command_LeavesServerArgumentsAlone()
    {
        Assert.False(Command().IsRequested);
        Assert.False(Command("--AllowWrites=true").IsRequested);

        UpdateCommand Command(params string[] args) =>
            new(args, new FixedUpdateSettings(new ServerOptions()), new TestUpdaterFactory(token => CreateUpdater(token: token)), new NoPreload());
    }

    private sealed class FixedUpdateSettings : IUpdateSettings
    {
        private readonly ServerOptions _options;

        public FixedUpdateSettings(ServerOptions options) => _options = options;

        public ServerOptions Load(TextWriter output) => _options;
    }

    private sealed class TestUpdaterFactory : IUpdaterFactory
    {
        private readonly Func<string?, Updater> _create;

        public TestUpdaterFactory(Func<string?, Updater> create) => _create = create;

        public Updater Create(string? token) => _create(token);
    }

    private sealed class NoPreload : IAssemblyPreloader
    {
        public void Preload()
        {
        }
    }
}