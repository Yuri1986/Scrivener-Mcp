using Scrivener.Core.Common.Exceptions;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

/// <summary>
/// A backup folder with a mark the server cannot read, as an older version could leave it when the disk filled up.
/// The server does not guess what that change did: it stops and says which file to look at.
/// </summary>
public sealed class ForUnreadableMarkOfUnfinishedChange : ProjectWriterTestBase
{
    [Test]
    [Arguments("")]
    [Arguments("{\"id\":\"12ab")]
    [Arguments("null")]
    public async Task WriteIsRefusedWithThePathOfTheMark(string content)
    {
        var mark = LeaveMark(content);
        var before = State();

        var message = Assert.Throws<ScrivenerException>(() => SetSynopsis(Writer(), "x")).Message;

        await Assert.That(message).Contains("The record of an unfinished change cannot be read");
        await Assert.That(message).Contains(mark);
        await Assert.That(State()).IsEquivalentTo(before);
    }

    [Test]
    public async Task UndoIsRefusedWithThePathOfTheMark()
    {
        var mark = LeaveMark("");

        await Assert.That(Assert.Throws<ScrivenerException>(() => Writer().UndoLast(Fixture.Open())).Message).Contains(mark);
    }

    [Test]
    public async Task CountsAsUnfinishedChange()
    {
        LeaveMark("");

        await Assert.That(Changes().HasUnfinishedChange(Fixture.Open())).IsTrue();
    }

    [Test]
    public async Task RemovedByTheAuthor_LetsTheServerWriteAgain()
    {
        File.Delete(LeaveMark(""));

        await Assert.That(SetSynopsis(Writer(), "after the clean-up")).IsNotNull();
    }

    /// <summary>One change that went well gives the project its backup folder; the mark goes into a folder of another change next to it.</summary>
    private string LeaveMark(string content)
    {
        SetSynopsis(Writer(), "first");
        var folder = Path.Combine(Directory.GetDirectories(Backups).Single(), "20260101-000000-000-0badc0de");
        Directory.CreateDirectory(folder);
        var mark = Path.Combine(folder, "pending.json");
        File.WriteAllText(mark, content);
        return mark;
    }
}