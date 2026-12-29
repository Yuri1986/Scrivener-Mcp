using Scrivener.Core.Common.Exceptions;
using Scrivener.Mcp.Updates.Models;
using Scrivener.Mcp.Updates.Services;

namespace Scrivener.Tests.Integration.Updates.WhenInstallingUpdate;

public sealed class ForProcessThatCannotBeUpdated : UpdateTestBase
{
    private const string Refusal = "Updating works only for a released ScrivenerMcp.exe, on Windows.";

    [Test]
    public async Task OffersTheVersionButRefusesToInstallIt()
    {
        GitHub.Add("1.1.0");
        var updater = DevelopmentBuild();
        var release = await updater.FindAsync(Version("1.1.0"), Token);

        await Assert.That(updater.ShouldOffer(release)).IsTrue();
        await Assert.That(updater.WaitingForRestart).IsNull();
        await Assert.That((await Assert.ThrowsAsync<ScrivenerException>(() => updater.InstallAsync(release, Token)))!.Message).IsEqualTo(Refusal);
        await Assert.That(File.ReadAllText(Exe)).IsEqualTo("1.0.0");
    }

    [Test]
    public async Task RefusesToRollBack() =>
        await Assert.That(Assert.Throws<ScrivenerException>(() => DevelopmentBuild().Rollback()).Message).IsEqualTo(Refusal);

    private Updater DevelopmentBuild() => new(
        new GitHubReleases(null, new HttpClient(GitHub, disposeHandler: false)),
        () => null,
        Version("1.0.0"),
        new Lazy<UpdateChannel>(() => UpdateChannel.Parse(null)));
}