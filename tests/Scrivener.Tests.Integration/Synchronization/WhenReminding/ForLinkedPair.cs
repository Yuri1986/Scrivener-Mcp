using Scrivener.Mcp.Hosting.Services;
using Scrivener.Tests.Common.Project.Services;
using Scrivener.Tests.Integration.Exchange;

namespace Scrivener.Tests.Integration.Synchronization.WhenReminding;

public sealed class ForLinkedPair : WikiExchangeTestBase
{
    [Fact]
    public void FollowsItsState()
    {
        var reminder = Services.Get<WikiReminder>();
        Assert.Null(reminder.Pending(Opened));
        var id = Imported();
        Assert.Null(reminder.For(Opened, id));
        Assert.Null(reminder.Pending(Opened));
        Assert.Null(reminder.For(Opened, TestProject.Scene1));

        Editor.SetSynopsis(Opened, id, "New synopsis");
        Assert.Contains("push_to_wiki", reminder.For(Opened, id), StringComparison.Ordinal);
        Assert.Contains("to push to the wiki: 1", reminder.Pending(Opened), StringComparison.Ordinal);

        Writer.UndoLast(Opened);
        EditArticle("Drugi wiersz", "Line from the wiki");
        Assert.Contains("pull_from_wiki", reminder.For(Opened, id), StringComparison.Ordinal);
        Assert.Contains("to pull from the wiki: 1", reminder.Pending(Opened), StringComparison.Ordinal);

        EditDocument(id, "Drugi wiersz", "Line from Scrivener");
        Assert.Contains("different changes", reminder.For(Opened, id), StringComparison.Ordinal);

        Directory.Delete(Root, recursive: true);
        Assert.Contains("Could not check", reminder.For(Opened, id), StringComparison.Ordinal);
    }
}