using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenCreatingPage;

public sealed class ForServerFolder : WritableProjectTestBase
{
    [Fact]
    public void CreatesItBeforeTrash_AndUndoRestoresEveryByte()
    {
        var before = State();
        var result = Pages.CreatePage(Opened, "Postać: Żaneta & \"spółka\"", "# Żaneta\n\n> Źdźbło", "Postacie");

        Assert.Equal(["Claude Folder", "Postacie"], result.CreatedFolders);
        var page = Opened.Find(result.Id);
        Assert.Equal("Claude Folder/Postacie/Postać: Żaneta & \"spółka\"", page.Path);
        Assert.Equal(["Szkic", "Badania", "Claude Folder", "Kosz"], Opened.Roots.Select(r => r.Title));
        Assert.Equal("# Żaneta\n\n> Źdźbło", ReadMarkdown(result.Id));

        // content.styles has no checksum, and the font comes from the project.
        var checksums = File.ReadAllText(Fixture.DataFile("", "docs.checksum"));
        Assert.Contains($"{result.Id}/content.rtf=", checksums, StringComparison.Ordinal);
        Assert.DoesNotContain("content.styles", checksums, StringComparison.Ordinal);
        var header = File.ReadAllText(Fixture.DataFile(TestProject.Scene1, "content.rtf")).Split("\\pard")[0];
        Assert.StartsWith(header, File.ReadAllText(Fixture.DataFile(result.Id, "content.rtf")), StringComparison.Ordinal);

        Writer.UndoLast(Opened);
        Assert.Equal(before, State());
    }

    [Fact]
    public void ReusesFoldersForSecondPage()
    {
        Pages.CreatePage(Opened, "a", "x", "Postacie");
        Assert.Empty(Pages.CreatePage(Opened, "b", "x", "claude folder/postacie").CreatedFolders);
        Assert.Empty(Pages.CreatePage(Opened, "c", "x", null).CreatedFolders);
        Assert.Equal("Claude Folder/Postacie/a/d", Pages.CreatePage(Opened, "d", "x", "a").Document);

        Assert.Contains("already has", Assert.Throws<ScrivenerException>(() => Pages.CreatePage(Opened, "A", "y", "Postacie")).Message, StringComparison.Ordinal);
    }
}