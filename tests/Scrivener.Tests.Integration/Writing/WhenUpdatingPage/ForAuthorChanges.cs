using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Writing.Models;

namespace Scrivener.Tests.Integration.Writing.WhenUpdatingPage;

public sealed class ForAuthorChanges : PageEditorTestBase
{
    [Fact]
    public void KeepsThemUnlessTold()
    {
        var id = Editor.CreatePage(Opened, "a", "server version", null).Id;
        var path = Fixture.DataFile(id, "content.rtf");
        File.WriteAllText(path, File.ReadAllText(path).Replace("server version", "author version, different", StringComparison.Ordinal));

        Assert.Contains("overwrite", Assert.Throws<ScrivenerException>(() => Editor.UpdatePage(Opened, id, "new", AuthorChanges.Protect)).Message, StringComparison.Ordinal);
        Assert.Equal("author version, different", Read(id));

        Assert.NotNull(Editor.UpdatePage(Opened, id, "new", AuthorChanges.Overwrite).Entry);
        Assert.Equal("new", Read(id));

        File.WriteAllText(Fixture.DataFile(id, "content.comments"), "<Comments><Comment ID=\"x\"><![CDATA[{\\rtf1 a}]]></Comment></Comments>", new UTF8Encoding(false));
        Assert.Contains("comments", Assert.Throws<ScrivenerException>(() => Editor.UpdatePage(Opened, id, "z", AuthorChanges.Overwrite)).Message, StringComparison.Ordinal);
    }
}