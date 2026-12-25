using Scrivener.Core.Writing.Models;

namespace Scrivener.Tests.Integration.Writing.WhenUpdatingPage;

public sealed class ForServerPage : WritableProjectTestBase
{
    [Fact]
    public void ReplacesContentAndStyles()
    {
        var id = Pages.CreatePage(Opened, "a", "# Title ł", null).Id;
        Assert.Null(Pages.UpdatePage(Opened, id, "# Title ł\n", AuthorChanges.Protect).Entry);

        Assert.NotNull(Pages.UpdatePage(Opened, id, "no styles ó", AuthorChanges.Protect).Entry);
        Assert.Equal("no styles ó", ReadMarkdown(id));
        Assert.False(File.Exists(Fixture.DataFile(id, "content.styles")));

        Writer.UndoLast(Opened);
        Assert.Equal("# Title ł", ReadMarkdown(id));
        // An undone version must not pass for the server's last write.
        Assert.NotNull(Pages.UpdatePage(Opened, id, "third", AuthorChanges.Protect).Entry);
    }
}