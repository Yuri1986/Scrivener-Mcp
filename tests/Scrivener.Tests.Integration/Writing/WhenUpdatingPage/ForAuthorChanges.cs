using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Writing.Models;

namespace Scrivener.Tests.Integration.Writing.WhenUpdatingPage;

public sealed class ForAuthorChanges : WritableProjectTestBase
{
    [Fact]
    public void KeepsThemUnlessTold()
    {
        var id = Pages.CreatePage(Opened, "a", "server version", null).Id;
        var path = Fixture.DataFile(id, "content.rtf");
        File.WriteAllText(path, File.ReadAllText(path).Replace("server version", "author version, different", StringComparison.Ordinal));

        Assert.Contains("overwrite", Assert.Throws<ScrivenerException>(() => Pages.UpdatePage(Opened, id, "new", AuthorChanges.Protect)).Message, StringComparison.Ordinal);
        Assert.Equal("author version, different", ReadMarkdown(id));

        Assert.NotNull(Pages.UpdatePage(Opened, id, "new", AuthorChanges.Overwrite).Entry);
        Assert.Equal("new", ReadMarkdown(id));

        File.WriteAllText(Fixture.DataFile(id, "content.comments"), "<Comments><Comment ID=\"x\"><![CDATA[{\\rtf1 a}]]></Comment></Comments>", new UTF8Encoding(false));
        Assert.Contains("comments", Assert.Throws<ScrivenerException>(() => Pages.UpdatePage(Opened, id, "z", AuthorChanges.Overwrite)).Message, StringComparison.Ordinal);
    }
}