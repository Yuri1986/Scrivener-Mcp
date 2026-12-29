using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Writing.Models;
using Scrivener.Tests.Common.IO.Models;
using Scrivener.Tests.Common.IO.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

/// <summary>Files that someone else changed between two steps of the server. The server never decides which version wins.</summary>
public sealed class ForChangeByAuthorDuringWrite : ProjectWriterTestBase
{
    private const string Newer = "the author's newer words";

    [Test]
    public async Task AfterThePlanWasMade_NothingIsWritten()
    {
        var synopsis = Fixture.DataFile(TestProject.Scene1, "synopsis.txt");

        var message = Assert.Throws<ScrivenerException>(() => Writer().Apply(Fixture.Open(), Request(WriteOperation.SetSynopsis), p =>
        {
            p.Write(Data(TestProject.Scene1, "synopsis.txt"), Rtf);
            File.WriteAllText(synopsis, Newer);
        })).Message;

        await Assert.That(message).Contains("changed during the operation. Nothing was written");
        await Assert.That(File.ReadAllText(synopsis)).IsEqualTo(Newer);
        await Assert.That(ChangeFolders()).IsEmpty();
    }

    [Test]
    public async Task AfterAnInterruptedWrite_TheServerDoesNotRollBack()
    {
        Assert.Throws<ScrivenerException>(() => CreatePage(Writer(new FaultyWriter(2, WriteFault.KeepsThrowing))));
        File.AppendAllText(Fixture.ScrivxPath, "\n");
        var before = State();

        var message = Assert.Throws<ScrivenerException>(() => SetSynopsis(Writer(), "x")).Message;

        await Assert.That(message).Contains($"the file {Scrivx} has changed since then");
        await Assert.That(State()).IsEquivalentTo(before);
        await Assert.That(ChangeFolders().Length).IsEqualTo(1);
    }
}