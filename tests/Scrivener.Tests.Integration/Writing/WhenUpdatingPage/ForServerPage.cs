using Scrivener.Core.Writing.Models;

namespace Scrivener.Tests.Integration.Writing.WhenUpdatingPage;

public sealed class ForServerPage : WritableProjectTestBase
{
    [Test]
    public async Task ReplacesContentAndStyles()
    {
        var id = Pages.CreatePage(Opened, "a", "# Title ł", null).Id;
        await Assert.That(Pages.UpdatePage(Opened, id, "# Title ł\n", AuthorChanges.Protect).Entry).IsNull();

        await Assert.That(Pages.UpdatePage(Opened, id, "no styles ó", AuthorChanges.Protect).Entry).IsNotNull();
        await Assert.That(ReadMarkdown(id)).IsEqualTo("no styles ó");
        await Assert.That(File.Exists(Fixture.DataFile(id, "content.styles"))).IsFalse();

        Writer.UndoLast(Opened);
        await Assert.That(ReadMarkdown(id)).IsEqualTo("# Title ł");
        // An undone version must not pass for the server's last write.
        await Assert.That(Pages.UpdatePage(Opened, id, "third", AuthorChanges.Protect).Entry).IsNotNull();
    }
}