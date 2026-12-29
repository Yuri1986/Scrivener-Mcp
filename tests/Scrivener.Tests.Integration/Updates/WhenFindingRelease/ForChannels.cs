using System.Net;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Mcp.Updates.Models;
using Scrivener.Mcp.Updates.Services;

namespace Scrivener.Tests.Integration.Updates.WhenFindingRelease;

public sealed class ForChannels : UpdateTestBase
{
    [Test]
    public async Task PicksByChannelAndSkipsUnusableReleases()
    {
        GitHub.Add("1.1.0").Add("1.2.0-rc.1").Add("1.2.0-dev.7").Add("1.3.0-dev.1").Add("1.0.0")
            .Add("3.0.0", draft: true).Add("4.0.0", complete: false).Add("5.0.0", prerelease: true);

        await Assert.That((await In(null).FindLatestAsync(Token))?.Version.ToString()).IsEqualTo("1.1.0");
        await Assert.That((await In("stable").FindLatestAsync(Token))?.Version.ToString()).IsEqualTo("1.1.0");
        await Assert.That((await In(" RC ").FindLatestAsync(Token))?.Version.ToString()).IsEqualTo("1.2.0-rc.1");
        await Assert.That((await In("dev").FindLatestAsync(Token))?.Version.ToString()).IsEqualTo("1.3.0-dev.1");
        await Assert.ThrowsAsync<ScrivenerException>(() => In(null).FindAsync(Version("4.0.0"), Token));

        Updater In(string? channel) => CreateUpdater(new UpdateOptions(channel, null));
    }

    [Test]
    public async Task UnknownChannel_IsRefusedBeforeTheNetworkAndLeavesTheRestWorking()
    {
        GitHub.Add("1.1.0");
        var updater = CreateUpdater(new UpdateOptions("nightly", null));
        GitHub.Status = HttpStatusCode.InternalServerError;

        var refusal = await Assert.ThrowsAsync<ScrivenerException>(() => updater.FindLatestAsync(Token));

        await Assert.That(refusal!.Message).IsEqualTo("Unknown update channel “nightly”. Allowed: stable, rc, dev.");
        GitHub.Status = HttpStatusCode.OK;
        await Assert.That((await updater.FindAsync(Version("1.1.0"), Token)).Version).IsEqualTo(Version("1.1.0"));
        await Assert.That(updater.ShouldOffer(await updater.FindAsync(Version("1.1.0"), Token))).IsTrue();
    }
}