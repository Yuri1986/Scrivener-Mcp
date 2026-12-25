using System.Text;

using Scrivener.Core.Writing.Models;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

public sealed class ForPages : ProjectWriterTestBase
{
    [Fact]
    public void CanBeCreatedUpdatedAndUndone_ButForeignDocumentsCannot()
    {
        var before = State();
        var writer = Writer();
        CreatePage(writer);

        Assert.Equal("Claude Folder/New page ż", Fixture.Open().Find(Page).Path);
        Assert.True(Directory.Exists(Path.Combine(Fixture.DirectoryPath, "Files", "Data", Inbox)));

        var updated = Encoding.ASCII.GetBytes(@"{\rtf1\ansi second}");
        Assert.NotNull(writer.Apply(Fixture.Open(), Request(WriteOperation.UpdatePage, Page), p => p.Write(Data(Page, "content.rtf"), updated)));
        AssertDenied("is not among", () => writer.Apply(
            Fixture.Open(), Request(WriteOperation.PullFromWiki, Page), p => p.Write(Data(Page, "content.rtf"), Rtf)));
        AssertDenied("is not among", () => Writer(backups: Path.Combine(Fixture.Root, "empty journal")).Apply(
            Fixture.Open(), Request(WriteOperation.UpdatePage, Page), p => p.Write(Data(Page, "content.rtf"), Rtf)));
        var research = Fixture.Open().Find("Nowy dokument ą").Id;
        AssertDenied("is not among", () => writer.Apply(
            Fixture.Open(), Request(WriteOperation.UpdatePage, research), p => p.Write(Data(research, "content.rtf"), Rtf)));

        writer.UndoLast(Fixture.Open());
        Assert.Equal("new", Fixture.Open().ReadContent(Fixture.Open().Find(Page)).PlainText);
        writer.UndoLast(Fixture.Open());
        Assert.Equal(before, State());
    }
}