using Scrivener.Tests.Common.Project.Services;
using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Synchronization.WhenReadingLinkStatus;

public sealed class ForBrokenLinks : WikiExchangeTestBase
{
    [Fact]
    public void ReportsThem()
    {
        var id = Imported();
        File.Move(Article(Ala), Article("Postacie/Alice.md"));

        var statuses = Sync.Status(Opened, Store, null, null);

        Assert.All(statuses, s => Assert.Equal(LinkState.Broken, s.State));
        Assert.Equal([Ala, "Postacie/Alice.md"], statuses.Select(s => s.WikiPath));
        Refused("Broken link", () => Sync.Pull(Opened, Store, id, OtherSideChanges.Discard));
        Refused("is not linked", () => Sync.Status(Opened, Store, null, "Empty"));
        Refused("is not linked", () => Sync.Pull(Opened, Store, TestProject.Scene1, OtherSideChanges.Discard));
    }
}