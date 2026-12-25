using System.Net;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Mcp.Updates.Services;

namespace Scrivener.Tests.Integration.Updates.WhenCheckingForUpdates;

public sealed class ForFailedCheck : UpdateTestBase
{
    [Fact]
    public async Task KeepsTheReasonUntilNextSuccess()
    {
        GitHub.Add("1.1.0");
        using var monitor = new UpdateMonitor(CreateUpdater(), Options.Create(new ServerOptions()), NullLogger<UpdateMonitor>.Instance);
        Assert.Null(monitor.Failure);

        GitHub.Status = HttpStatusCode.NotFound;
        await Assert.ThrowsAsync<ScrivenerException>(() => monitor.CheckAsync(Token));
        Assert.Contains("GitHubToken", monitor.Failure, StringComparison.Ordinal);
        Assert.Null(monitor.Notice);

        GitHub.Status = HttpStatusCode.OK;
        await monitor.CheckAsync(Token);
        Assert.Null(monitor.Failure);
        Assert.NotNull(monitor.Notice);
    }
}