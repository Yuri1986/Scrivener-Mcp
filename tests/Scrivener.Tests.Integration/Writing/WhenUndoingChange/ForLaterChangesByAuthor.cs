using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenUndoingChange;

public sealed class ForLaterChangesByAuthor : ProjectWriterTestBase
{
    [Test]
    public async Task RefusesWhenFileChanged()
    {
        var writer = Writer();
        SetSynopsis(writer, "first");
        File.WriteAllText(Fixture.DataFile(TestProject.Scene1, "synopsis.txt"), "manual change by the author ę");
        var before = State();

        await Assert.That(Assert.Throws<ScrivenerException>(() => writer.UndoLast(Fixture.Open())).Message).Contains("Not undone");
        await Assert.That(State()).IsEquivalentTo(before);
    }

    [Test]
    public async Task RefusesWhenNewPageGotMoreFiles()
    {
        var writer = Writer();
        CreatePage(writer);
        File.WriteAllText(Fixture.DataFile(Page, "notes.rtf"), "x");

        await Assert.That(Assert.Throws<ScrivenerException>(() => writer.UndoLast(Fixture.Open())).Message).Contains("notes.rtf");
    }
}