using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.IO.Models;
using Scrivener.Tests.Common.IO.Services;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

public sealed class ForFailedWrite : ProjectWriterTestBase
{
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    public async Task IsRolledBack(int failingWrite)
    {
        var before = State();
        foreach (var fault in new[] { WriteFault.Throws, WriteFault.WritesWrongContent })
        {
            var message = Assert.Throws<ScrivenerException>(() => CreatePage(Writer(new FaultyWriter(failingWrite, fault)))).Message;

            await Assert.That(message).Contains("rolled back");
            await Assert.That(State()).IsEquivalentTo(before);
            await Assert.That(History()).IsEmpty();
        }
    }

    [Test]
    public async Task RollsBackInterruptedWriteBeforeNextChange()
    {
        var before = State();
        var message = Assert.Throws<ScrivenerException>(() => CreatePage(Writer(new FaultyWriter(2, WriteFault.KeepsThrowing)))).Message;
        await Assert.That(message).Contains("Backup of the files from before the change");
        await Assert.That(State()).IsNotEquivalentTo(before);

        var writer = Writer();
        SetSynopsis(writer, "after the crash");
        writer.UndoLast(Fixture.Open());

        await Assert.That(State()).IsEquivalentTo(before);
    }
}