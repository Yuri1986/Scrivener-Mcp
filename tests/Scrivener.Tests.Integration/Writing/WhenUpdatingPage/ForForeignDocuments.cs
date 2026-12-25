using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Writing.Models;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenUpdatingPage;

public sealed class ForForeignDocuments : WritableProjectTestBase
{
    [Test]
    [Arguments(TestProject.Scene1, "in the manuscript")]
    [Arguments("Miejsce: Gród Żmijowy", "is not among")]
    [Arguments("Do usunięcia", "is not among")]
    public async Task RefusesThem(string document, string reason)
    {
        var before = State();
        var message = Assert.Throws<ScrivenerException>(() => Pages.UpdatePage(Opened, document, "x", AuthorChanges.Overwrite)).Message;

        await Assert.That(message).Contains(reason);
        await Assert.That(State()).IsEquivalentTo(before);
    }

    [Test]
    public async Task RefusesPageMovedToDraft()
    {
        var id = Pages.CreatePage(Opened, "a", "x", null).Id;
        // The author moves the page to the draft and then asks for a change.
        var xml = System.Xml.Linq.XDocument.Load(Fixture.ScrivxPath);
        var page = xml.Descendants("BinderItem").Single(i => (string?)i.Attribute("UUID") == id);
        page.Remove();
        xml.Descendants("BinderItem").First(i => (string?)i.Attribute("Type") == "DraftFolder").Element("Children")!.Add(page);
        xml.Save(Fixture.ScrivxPath);

        await Assert.That(Assert.Throws<ScrivenerException>(
            () => Pages.UpdatePage(Opened, id, "y", AuthorChanges.Overwrite)).Message).Contains("in the manuscript");
    }
}