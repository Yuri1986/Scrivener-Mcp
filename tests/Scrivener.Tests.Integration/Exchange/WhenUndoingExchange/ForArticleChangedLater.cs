namespace Scrivener.Tests.Integration.Exchange.WhenUndoingExchange;

public sealed class ForArticleChangedLater : WikiExchangeTestBase
{
    [Test]
    public async Task IsRefused()
    {
        Exchange.Import(Opened, Store, Ala, null);
        File.AppendAllText(Article(Ala), "the author's addition\n");
        var before = State();

        await Refused("has changed since that change", () => Writer.UndoLast(Opened));
        await Assert.That(State()).IsEquivalentTo(before);
    }
}