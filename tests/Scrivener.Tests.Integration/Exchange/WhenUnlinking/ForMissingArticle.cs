using System.Xml.Linq;

namespace Scrivener.Tests.Integration.Exchange.WhenUnlinking;

public sealed class ForMissingArticle : WikiExchangeTestBase
{
    [Fact]
    public void StillUnlinksTheDocument()
    {
        var result = Exchange.Import(Opened, Store, Ala, null);
        File.Delete(Article(Ala));

        Exchange.Unlink(Opened, Store, result.Id);

        Assert.Null(Opened.Definitions.WikiPath(Opened.Find(result.Id)));
        Assert.Single(XDocument.Load(Fixture.ScrivxPath).Descendants("MetaDataField"), f => (string?)f.Attribute("ID") == "wikipath");
        Refused("is not linked", () => Exchange.Unlink(Opened, Store, result.Id));
    }
}