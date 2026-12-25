using Scrivener.Core.Common.Exceptions;
using Scrivener.Mcp.Updates.Models;

namespace Scrivener.Tests.Integration.Updates.WhenFindingRelease;

public sealed class ForChannels : UpdateTestBase
{
    [Fact]
    public async Task PicksByChannelAndSkipsUnusableReleases()
    {
        GitHub.Add("1.1.0").Add("1.2.0-rc.1").Add("1.2.0-dev.7").Add("1.3.0-dev.1").Add("1.0.0")
            .Add("3.0.0", draft: true).Add("4.0.0", complete: false).Add("5.0.0", prerelease: true);
        var updater = CreateUpdater();

        Assert.Equal("1.1.0", (await updater.FindLatestAsync(ReleaseKind.Stable, Token))?.Version.ToString());
        Assert.Equal("1.2.0-rc.1", (await updater.FindLatestAsync(ReleaseKind.Rc, Token))?.Version.ToString());
        Assert.Equal("1.3.0-dev.1", (await updater.FindLatestAsync(ReleaseKind.Dev, Token))?.Version.ToString());
        await Assert.ThrowsAsync<ScrivenerException>(() => updater.FindAsync(Version("4.0.0"), Token));
        Assert.Throws<ScrivenerException>(() => ReleaseVersion.ParseChannel("nightly"));
    }
}