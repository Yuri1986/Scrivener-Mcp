using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Scrivener.Core.Configuration.Models;
using Scrivener.Mcp.Updates.Services;

namespace Scrivener.Tests.Integration.Updates.WhenCheckingForUpdates;

public sealed class ForNewVersion : UpdateTestBase
{
    [Test]
    public async Task OffersItOncePerCheck()
    {
        GitHub.Add("1.1.0", body: "## Changes\n\n- Something new (#1)\n\n## Installation\n\nUnpack the zip").Add("1.2.0-rc.1");
        var updater = CreateUpdater();
        using var monitor = new UpdateMonitor(updater, Options.Create(new ServerOptions()), NullLogger<UpdateMonitor>.Instance);
        await Assert.That(monitor.TakeNotice()).IsNull();

        await monitor.CheckAsync(Token);
        var notice = monitor.TakeNotice();
        await Assert.That(notice).Contains("1.1.0 (running: 1.0.0)");
        await Assert.That(notice).Contains("Something new (#1)");
        await Assert.That(notice).DoesNotContain("Unpack");
        await Assert.That(monitor.TakeNotice()).IsNull();
        await Assert.That(monitor.Notice).IsNotNull();

        // After an installation (until the restart) and after a rollback there is nothing to offer.
        await updater.InstallAsync(await updater.FindAsync(Version("1.1.0"), Token), Token);
        await Assert.That(monitor.Notice).IsNull();
        await Assert.That(monitor.Status).Contains("1.1.0 is already installed");
        updater.Rollback();
        await Assert.That(monitor.Notice).IsNull();
        await Assert.That(monitor.Status).IsNull();
    }
}