using System.Text;

using Scrivener.Core.Writing.Models;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

public sealed class ForPages : ProjectWriterTestBase
{
    [Test]
    public async Task CanBeCreatedUpdatedAndUndone_ButForeignDocumentsCannot()
    {
        var before = State();
        var writer = Writer();
        CreatePage(writer);

        await Assert.That(Fixture.Open().Find(Page).Path).IsEqualTo("Claude Folder/New page ż");
        await Assert.That(Directory.Exists(Path.Combine(Fixture.DirectoryPath, "Files", "Data", Inbox))).IsTrue();

        var updated = Encoding.ASCII.GetBytes(@"{\rtf1\ansi second}");
        await Assert.That(writer.Apply(Fixture.Open(), Request(WriteOperation.UpdatePage, Page), p => p.Write(Data(Page, "content.rtf"), updated))).IsNotNull();
        await AssertDenied("is not among", () => writer.Apply(
            Fixture.Open(), Request(WriteOperation.PullFromWiki, Page), p => p.Write(Data(Page, "content.rtf"), Rtf)));
        await AssertDenied("is not among", () => Writer(backups: Path.Combine(Fixture.Root, "empty journal")).Apply(
            Fixture.Open(), Request(WriteOperation.UpdatePage, Page), p => p.Write(Data(Page, "content.rtf"), Rtf)));
        var research = Fixture.Open().Find("Nowy dokument ą").Id;
        await AssertDenied("is not among", () => writer.Apply(
            Fixture.Open(), Request(WriteOperation.UpdatePage, research), p => p.Write(Data(research, "content.rtf"), Rtf)));

        writer.UndoLast(Fixture.Open());
        await Assert.That(Fixture.Open().ReadContent(Fixture.Open().Find(Page)).PlainText).IsEqualTo("new");
        writer.UndoLast(Fixture.Open());
        await Assert.That(State()).IsEquivalentTo(before);
    }

    /// <summary>A page of the server may get new content, but the server never deletes content.</summary>
    [Test]
    public async Task ContentOfServerPage_IsNeverDeleted()
    {
        var writer = Writer();
        CreatePage(writer);

        await AssertDenied("is not among the pages this operation may change", () => writer.Apply(
            Fixture.Open(), Request(WriteOperation.UpdatePage, Page), p => p.Write(Data(Page, "content.rtf"), null)));
    }
}