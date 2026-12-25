using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Writing.Models;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenUpdatingPage;

public sealed class ForForeignDocuments : WritableProjectTestBase
{
    [Theory]
    [InlineData(TestProject.Scene1, "in the manuscript")]
    [InlineData("Miejsce: Gród Żmijowy", "is not among")]
    [InlineData("Do usunięcia", "is not among")]
    public void RefusesThem(string document, string reason)
    {
        var before = State();
        var message = Assert.Throws<ScrivenerException>(() => Pages.UpdatePage(Opened, document, "x", AuthorChanges.Overwrite)).Message;

        Assert.Contains(reason, message, StringComparison.Ordinal);
        Assert.Equal(before, State());
    }

    [Fact]
    public void RefusesPageMovedToDraft()
    {
        var id = Pages.CreatePage(Opened, "a", "x", null).Id;
        // The author moves the page to the draft and then asks for a change.
        var xml = System.Xml.Linq.XDocument.Load(Fixture.ScrivxPath);
        var page = xml.Descendants("BinderItem").Single(i => (string?)i.Attribute("UUID") == id);
        page.Remove();
        xml.Descendants("BinderItem").First(i => (string?)i.Attribute("Type") == "DraftFolder").Element("Children")!.Add(page);
        xml.Save(Fixture.ScrivxPath);

        Assert.Contains("in the manuscript", Assert.Throws<ScrivenerException>(
            () => Pages.UpdatePage(Opened, id, "y", AuthorChanges.Overwrite)).Message, StringComparison.Ordinal);
    }
}