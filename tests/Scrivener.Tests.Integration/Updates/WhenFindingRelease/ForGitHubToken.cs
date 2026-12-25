using System.Net;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Mcp.Updates.Models;

namespace Scrivener.Tests.Integration.Updates.WhenFindingRelease;

public sealed class ForGitHubToken : UpdateTestBase
{
    [Test]
    public async Task IsSentButNeverShown()
    {
        const string secret = "github_pat_secret";
        GitHub.Add("1.1.0");
        await CreateUpdater(token: $" {secret}\n").FindLatestAsync(ReleaseKind.Stable, Token);
        await Assert.That(GitHub.Requests.Single().Authorization).IsEqualTo($"Bearer {secret}");

        foreach (var status in new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden, HttpStatusCode.NotFound, HttpStatusCode.BadGateway })
        {
            GitHub.Status = status;
            var error = await Assert.ThrowsAsync<ScrivenerException>(() => CreateUpdater(token: secret).FindLatestAsync(ReleaseKind.Stable, Token));
            await Assert.That(error!.ToString()).DoesNotContain(secret);
        }

        var invalid = await Assert.ThrowsAsync<ScrivenerException>(() => CreateUpdater(token: "secret\nż").FindLatestAsync(ReleaseKind.Stable, Token));
        await Assert.That(invalid!.ToString()).DoesNotContain("secret");

        GitHub.Status = HttpStatusCode.NotFound;
        var anonymous = await Assert.ThrowsAsync<ScrivenerException>(() => CreateUpdater().FindLatestAsync(ReleaseKind.Stable, Token));
        await Assert.That(anonymous!.Message).Contains("GitHubToken is needed");
    }
}