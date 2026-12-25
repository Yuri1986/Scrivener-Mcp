namespace Scrivener.Tests.Integration.Exchange.WhenUndoingExchange;

public sealed class ForArticleChangedLater : WikiExchangeTestBase
{
    [Fact]
    public void IsRefused()
    {
        Exchange.Import(Opened, Store, Ala, null);
        File.AppendAllText(Article(Ala), "the author's addition\n");
        var before = State();

        Refused("has changed since that change", () => Writer.UndoLast(Opened));
        Assert.Equal(before, State());
    }
}