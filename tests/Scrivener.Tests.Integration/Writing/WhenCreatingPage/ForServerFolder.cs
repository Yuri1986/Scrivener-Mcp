using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Writing.WhenCreatingPage;

public sealed class ForServerFolder : WritableProjectTestBase
{
    [Test]
    public async Task CreatesItBeforeTrash_AndUndoRestoresEveryByte()
    {
        var before = State();
        var result = Pages.CreatePage(Opened, "Postać: Żaneta & \"spółka\"", "# Żaneta\n\n> Źdźbło", "Postacie");

        await Assert.That(result.CreatedFolders).IsEquivalentTo(["Claude Folder", "Postacie"], CollectionOrdering.Matching);
        var page = Opened.Find(result.Id);
        await Assert.That(page.Path).IsEqualTo("Claude Folder/Postacie/Postać: Żaneta & \"spółka\"");
        await Assert.That(Opened.Roots.Select(r => r.Title)).IsEquivalentTo(["Szkic", "Badania", "Claude Folder", "Kosz"], CollectionOrdering.Matching);
        await Assert.That(ReadMarkdown(result.Id)).IsEqualTo("# Żaneta\n\n> Źdźbło");

        // content.styles has no checksum, and the font comes from the project.
        var checksums = File.ReadAllText(Fixture.DataFile("", "docs.checksum"));
        await Assert.That(checksums).Contains($"{result.Id}/content.rtf=");
        await Assert.That(checksums).DoesNotContain("content.styles");
        var header = File.ReadAllText(Fixture.DataFile(TestProject.Scene1, "content.rtf")).Split("\\pard")[0];
        await Assert.That(File.ReadAllText(Fixture.DataFile(result.Id, "content.rtf"))).StartsWith(header);

        Writer.UndoLast(Opened);
        await Assert.That(State()).IsEquivalentTo(before);
    }

    [Test]
    public async Task ReusesFoldersForSecondPage()
    {
        Pages.CreatePage(Opened, "a", "x", "Postacie");
        await Assert.That(Pages.CreatePage(Opened, "b", "x", "claude folder/postacie").CreatedFolders).IsEmpty();
        await Assert.That(Pages.CreatePage(Opened, "c", "x", null).CreatedFolders).IsEmpty();
        await Assert.That(Pages.CreatePage(Opened, "d", "x", "a").Document).IsEqualTo("Claude Folder/Postacie/a/d");

        await Assert.That(Assert.Throws<ScrivenerException>(() => Pages.CreatePage(Opened, "A", "y", "Postacie")).Message).Contains("already has");
    }
}