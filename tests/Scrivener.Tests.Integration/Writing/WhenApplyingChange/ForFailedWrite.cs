using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.IO.Models;
using Scrivener.Tests.Common.IO.Services;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

public sealed class ForFailedWrite : ProjectWriterTestBase
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void IsRolledBack(int failingWrite)
    {
        var before = State();
        foreach (var fault in new[] { WriteFault.Throws, WriteFault.WritesWrongContent })
        {
            var message = Assert.Throws<ScrivenerException>(() => CreatePage(Writer(new FaultyWriter(failingWrite, fault)))).Message;

            Assert.Contains("rolled back", message, StringComparison.Ordinal);
            Assert.Equal(before, State());
            Assert.Empty(History());
        }
    }

    [Fact]
    public void RollsBackInterruptedWriteBeforeNextChange()
    {
        var before = State();
        var message = Assert.Throws<ScrivenerException>(() => CreatePage(Writer(new FaultyWriter(2, WriteFault.KeepsThrowing)))).Message;
        Assert.Contains("Backup of the files from before the change", message, StringComparison.Ordinal);
        Assert.NotEqual(before, State());

        var writer = Writer();
        SetSynopsis(writer, "after the crash");
        writer.UndoLast(Fixture.Open());

        Assert.Equal(before, State());
    }
}