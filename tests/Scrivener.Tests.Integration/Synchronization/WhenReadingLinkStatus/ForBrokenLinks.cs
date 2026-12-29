using Scrivener.Tests.Common.Project.Services;
using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Synchronization.WhenReadingLinkStatus;

public sealed class ForBrokenLinks : WikiExchangeTestBase
{
    [Test]
    public async Task ReportsThem()
    {
        var id = await Imported();
        File.Move(Article(Ala), Article("Postacie/Alice.md"));

        var statuses = Links.Status(Opened, Store, null, null);

        foreach (var s in statuses)
        {
            await Assert.That(s.State).IsEqualTo(LinkState.Broken);
        }
        await Assert.That(statuses.Select(s => s.WikiPath)).IsEquivalentTo([Ala, "Postacie/Alice.md"], CollectionOrdering.Matching);
        await Refused("Broken link", () => Sync.Pull(Opened, Store, id, OtherSideChanges.Discard));
        await Refused("is not linked", () => Links.Status(Opened, Store, null, "Empty"));
        await Refused("is not linked", () => Sync.Pull(Opened, Store, TestProject.Scene1, OtherSideChanges.Discard));
    }
}