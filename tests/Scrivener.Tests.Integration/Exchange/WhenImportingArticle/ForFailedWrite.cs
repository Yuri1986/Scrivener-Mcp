using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.IO.Services;
using Scrivener.Wiki.Exchange.Services;

namespace Scrivener.Tests.Integration.Exchange.WhenImportingArticle;

public sealed class ForFailedWrite : WikiExchangeTestBase
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    public void RestoresBothSides(int failingWrite)
    {
        var before = State();
        var broken = new TestServices(Options, new FaultyWriter(failingWrite)).Get<WikiExchange>();

        Refused("rolled back", () => broken.Import(Opened, Store, Ala, null));
        Assert.Equal(before, State());
    }
}