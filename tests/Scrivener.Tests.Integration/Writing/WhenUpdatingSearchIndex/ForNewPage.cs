using System.Xml.Linq;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Writing.WhenUpdatingSearchIndex;

public sealed class ForNewPage : SearchIndexTestBase
{
    [Test]
    public async Task IsIndexedInOrder_AndRemovedByUndo()
    {
        var original = File.ReadAllBytes(IndexPath);
        var id = Pages.CreatePage(Opened, "New ż", "content ść **of the page**", "Postacie").Id;

        await Assert.That(Entry(id)!.Element("Title")!.Value).IsEqualTo("New ż");
        await Assert.That(Entry(id)!.Element("Text")!.Value).IsEqualTo("content ść of the page");
        var ids = XDocument.Load(IndexPath).Descendants("Document").Select(d => (string)d.Attribute("ID")!).ToList();
        await Assert.That(ids).IsEquivalentTo(ids.Order(StringComparer.Ordinal), CollectionOrdering.Matching);
        await Assert.That(ids.Count).IsEqualTo(15);

        Writer.UndoLast(Opened);
        await Assert.That(File.ReadAllBytes(IndexPath)).IsEquivalentTo(original, CollectionOrdering.Matching);
    }
}