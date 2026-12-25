using Scrivener.Mcp.Hosting.Services;
using Scrivener.Tests.Common.Project.Services;
using Scrivener.Tests.Integration.Exchange;

namespace Scrivener.Tests.Integration.Synchronization.WhenReminding;

public sealed class ForLinkedPair : WikiExchangeTestBase
{
    [Test]
    public async Task FollowsItsState()
    {
        var reminder = Services.Get<WikiReminder>();
        await Assert.That(reminder.Pending(Opened)).IsNull();
        var id = await Imported();
        await Assert.That(reminder.For(Opened, id)).IsNull();
        await Assert.That(reminder.Pending(Opened)).IsNull();
        await Assert.That(reminder.For(Opened, TestProject.Scene1)).IsNull();

        Editor.SetSynopsis(Opened, id, "New synopsis");
        await Assert.That(reminder.For(Opened, id)).Contains("push_to_wiki");
        await Assert.That(reminder.Pending(Opened)).Contains("to push to the wiki: 1");

        Writer.UndoLast(Opened);
        await EditArticle("Drugi wiersz", "Line from the wiki");
        await Assert.That(reminder.For(Opened, id)).Contains("pull_from_wiki");
        await Assert.That(reminder.Pending(Opened)).Contains("to pull from the wiki: 1");

        await EditDocument(id, "Drugi wiersz", "Line from Scrivener");
        await Assert.That(reminder.For(Opened, id)).Contains("resolve_differences");

        Directory.Delete(Root, recursive: true);
        await Assert.That(reminder.For(Opened, id)).Contains("Could not check");
    }
}