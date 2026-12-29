using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.IO.Services;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

/// <summary>The backup comes before the first byte in the project, so a failure of it changes nothing and leaves nothing to trip over.</summary>
public sealed class ForFailedBackup : ProjectWriterTestBase
{
    [Test]
    [Arguments(Scrivx)]
    [Arguments("synopsis.txt")]
    [Arguments("pending.json")]
    public async Task StopsTheChange(string failingFile)
    {
        var before = State();

        Assert.Throws<IOException>(() => SetSynopsis(Writer(records: new FaultyRecords(failingFile)), "x"));

        await Assert.That(State()).IsEquivalentTo(before);
        await Assert.That(ChangeFolders()).IsEmpty();
    }

    [Test]
    [Arguments(Scrivx)]
    [Arguments("pending.json")]
    public async Task DoesNotBlockTheNextChange(string failingFile)
    {
        Assert.Throws<IOException>(() => SetSynopsis(Writer(records: new FaultyRecords(failingFile)), "x"));

        await Assert.That(SetSynopsis(Writer(), "after the full disk")).IsNotNull();
    }

    [Test]
    public async Task JournalThatCannotBeWritten_RollsTheChangeBack()
    {
        var before = State();

        var message = Assert.Throws<ScrivenerException>(() => SetSynopsis(Writer(records: new FaultyRecords("changelog.jsonl")), "x")).Message;

        await Assert.That(message).Contains("rolled back");
        await Assert.That(State()).IsEquivalentTo(before);
        await Assert.That(ChangeFolders()).IsEmpty();
    }
}