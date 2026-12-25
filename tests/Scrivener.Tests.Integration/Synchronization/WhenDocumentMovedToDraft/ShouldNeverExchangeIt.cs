using System.Text;
using System.Xml.Linq;

using Scrivener.Core.IO.Services;
using Scrivener.Core.Writing.Models;
using Scrivener.Tests.Common.Project.Services;
using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Synchronization.WhenDocumentMovedToDraft;

public sealed class ShouldNeverExchangeIt : WikiExchangeTestBase
{
    /// <summary>A document moved to the manuscript becomes prose: the exchange stops in both directions.</summary>
    [Fact]
    public void InEitherDirection()
    {
        var id = Imported();
        var xml = XDocument.Load(Fixture.ScrivxPath);
        var moved = xml.Descendants("BinderItem").Single(i => (string?)i.Attribute("UUID") == id);
        moved.Remove();
        xml.Descendants("BinderItem").Single(i => (string?)i.Attribute("UUID") == TestProject.Scene2).AddAfterSelf(moved);
        xml.Save(Fixture.ScrivxPath);
        EditDocument(id, "Drugi wiersz", "Prose");
        var before = State();

        Assert.Equal(LinkState.Broken, State(id));
        Refused("in the manuscript", () => Sync.Push(Opened, Store, id, PushStep.Write, OtherSideChanges.Discard));
        Refused("in the manuscript", () => Sync.Pull(Opened, Store, id, OtherSideChanges.Discard));
        foreach (var operation in new[] { WriteOperation.PushToWiki, WriteOperation.SaveWikiConflict, WriteOperation.PullFromWiki })
        {
            Refused("outside the manuscript", () => Writer.Apply(
                Opened, new ChangeRequest("test", operation, id, "", "", null, null), p => p.Write(WikiPaths.Prefix + Ala, [65])));
        }

        Refused("in the manuscript", () => Writer.Apply(
            Opened, new ChangeRequest("test", WriteOperation.PullFromWiki, id, "", "", null, null),
            p => p.Write($"Files/Data/{id}/content.rtf", Encoding.ASCII.GetBytes("{\\rtf1 x}"))));
        Assert.Equal(before, State());
    }
}