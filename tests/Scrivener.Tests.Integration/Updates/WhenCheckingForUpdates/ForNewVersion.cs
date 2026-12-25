using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Scrivener.Core.Configuration.Models;
using Scrivener.Mcp.Updates.Services;

namespace Scrivener.Tests.Integration.Updates.WhenCheckingForUpdates;

public sealed class ForNewVersion : UpdateTestBase
{
    [Fact]
    public async Task OffersItOncePerCheck()
    {
        GitHub.Add("1.1.0", body: "## Changes\n\n- Something new (#1)\n\n## Installation\n\nUnpack the zip").Add("1.2.0-rc.1");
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
}