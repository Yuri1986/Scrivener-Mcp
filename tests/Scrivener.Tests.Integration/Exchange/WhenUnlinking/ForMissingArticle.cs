using System.Xml.Linq;

namespace Scrivener.Tests.Integration.Exchange.WhenUnlinking;

public sealed class ForMissingArticle : WikiExchangeTestBase
{
    [Test]
    public async Task StillUnlinksTheDocument()
    {
        var result = Exchange.Import(Opened, Store, Ala, null);
        File.Delete(Article(Ala));

        Exchange.Unlink(Opened, Store, result.Id);

        await Assert.That(Opened.Definitions.WikiPath(Opened.Find(result.Id))).IsNull();
        await Assert.That(XDocument.Load(Fixture.ScrivxPath).Descendants("MetaDataField").Where(f => (string?)f.Attribute("ID") == "wikipath")).HasSingleItem();
        await Refused("is not linked", () => Exchange.Unlink(Opened, Store, result.Id));
    }
}