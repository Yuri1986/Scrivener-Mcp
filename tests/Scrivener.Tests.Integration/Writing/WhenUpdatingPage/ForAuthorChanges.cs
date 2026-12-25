using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Writing.Models;

namespace Scrivener.Tests.Integration.Writing.WhenUpdatingPage;

public sealed class ForAuthorChanges : WritableProjectTestBase
{
    [Test]
    public async Task KeepsThemUnlessTold()
    {
        var id = Pages.CreatePage(Opened, "a", "server version", null).Id;
        var path = Fixture.DataFile(id, "content.rtf");
        File.WriteAllText(path, File.ReadAllText(path).Replace("server version", "author version, different", StringComparison.Ordinal));

        await Assert.That(Assert.Throws<ScrivenerException>(() => Pages.UpdatePage(Opened, id, "new", AuthorChanges.Protect)).Message).Contains("overwrite");
        await Assert.That(ReadMarkdown(id)).IsEqualTo("author version, different");

        await Assert.That(Pages.UpdatePage(Opened, id, "new", AuthorChanges.Overwrite).Entry).IsNotNull();
        await Assert.That(ReadMarkdown(id)).IsEqualTo("new");

        File.WriteAllText(Fixture.DataFile(id, "content.comments"), "<Comments><Comment ID=\"x\"><![CDATA[{\\rtf1 a}]]></Comment></Comments>", new UTF8Encoding(false));
        await Assert.That(Assert.Throws<ScrivenerException>(() => Pages.UpdatePage(Opened, id, "z", AuthorChanges.Overwrite)).Message).Contains("comments");
    }
}