using Scrivener.Core.Writing.Models;

namespace Scrivener.Tests.Integration.Writing.WhenUpdatingPage;

public sealed class ForServerPage : PageEditorTestBase
{
    [Fact]
    public void ReplacesContentAndStyles()
    {
        var id = Editor.CreatePage(Opened, "a", "# Title ł", null).Id;
        Assert.Null(Editor.UpdatePage(Opened, id, "# Title ł\n", AuthorChanges.Protect).Entry);

        Assert.NotNull(Editor.UpdatePage(Opened, id, "no styles ó", AuthorChanges.Protect).Entry);
        Assert.Equal("no styles ó", Read(id));
        Assert.False(File.Exists(Fixture.DataFile(id, "content.styles")));

        Writer.UndoLast(Opened);
        Assert.Equal("# Title ł", Read(id));
        // An undone version must not pass for the server's last write.
        Assert.NotNull(Editor.UpdatePage(Opened, id, "third", AuthorChanges.Protect).Entry);
    }
}