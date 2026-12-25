using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.IO.Services;
using Scrivener.Wiki.Exchange.Services;

namespace Scrivener.Tests.Integration.Exchange.WhenImportingArticle;

public sealed class ForFailedWrite : WikiExchangeTestBase
{
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(5)]
    public async Task RestoresBothSides(int failingWrite)
    {
        var before = State();
        var broken = new TestServices(Options, new FaultyWriter(failingWrite)).Get<WikiExchange>();

        await Refused("rolled back", () => broken.Import(Opened, Store, Ala, null));
        await Assert.That(State()).IsEquivalentTo(before);
    }
}