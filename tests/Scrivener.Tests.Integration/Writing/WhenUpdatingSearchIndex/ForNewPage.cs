using System.Xml.Linq;

namespace Scrivener.Tests.Integration.Writing.WhenUpdatingSearchIndex;

public sealed class ForNewPage : SearchIndexTestBase
{
    [Fact]
    public void IsIndexedInOrder_AndRemovedByUndo()
    {
        var original = File.ReadAllBytes(IndexPath);
        var id = Pages.CreatePage(Opened, "New ż", "content ść **of the page**", "Postacie").Id;

        Assert.Equal("New ż", Entry(id)!.Element("Title")!.Value);
        Assert.Equal("content ść of the page", Entry(id)!.Element("Text")!.Value);
        var ids = XDocument.Load(IndexPath).Descendants("Document").Select(d => (string)d.Attribute("ID")!).ToList();
        Assert.Equal(ids.Order(StringComparer.Ordinal), ids);
        Assert.Equal(15, ids.Count);

        Writer.UndoLast(Opened);
        Assert.Equal(original, File.ReadAllBytes(IndexPath));
    }
}