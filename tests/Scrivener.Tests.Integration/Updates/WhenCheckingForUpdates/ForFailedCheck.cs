using System.Net;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Mcp.Updates.Services;

namespace Scrivener.Tests.Integration.Updates.WhenCheckingForUpdates;

public sealed class ForFailedCheck : UpdateTestBase
{
    [Test]
    public async Task KeepsTheReasonUntilNextSuccess()
    {
        GitHub.Add("1.1.0");
        using var monitor = new UpdateMonitor(CreateUpdater(), Options.Create(new ServerOptions()), NullLogger<UpdateMonitor>.Instance);
        await Assert.That(monitor.Failure).IsNull();

        GitHub.Status = HttpStatusCode.NotFound;
        await Assert.ThrowsAsync<ScrivenerException>(() => monitor.CheckAsync(Token));
        await Assert.That(monitor.Failure).Contains("GitHubToken");
        await Assert.That(monitor.Notice).IsNull();

        GitHub.Status = HttpStatusCode.OK;
        await monitor.CheckAsync(Token);
        await Assert.That(monitor.Failure).IsNull();
        await Assert.That(monitor.Notice).IsNotNull();
    }
}