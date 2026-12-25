using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenUndoingChange;

public sealed class ForLaterChangesByAuthor : ProjectWriterTestBase
{
    [Fact]
    public void RefusesWhenFileChanged()
    {
        var writer = Writer();
        SetSynopsis(writer, "first");
        File.WriteAllText(Fixture.DataFile(TestProject.Scene1, "synopsis.txt"), "manual change by the author ę");
        var before = State();

        Assert.Contains("Not undone", Assert.Throws<ScrivenerException>(() => writer.UndoLast(Fixture.Open())).Message, StringComparison.Ordinal);
        Assert.Equal(before, State());
    }

    [Fact]
    public void RefusesWhenNewPageGotMoreFiles()
    {
        var writer = Writer();
        CreatePage(writer);
        File.WriteAllText(Fixture.DataFile(Page, "notes.rtf"), "x");

        Assert.Contains("notes.rtf", Assert.Throws<ScrivenerException>(() => writer.UndoLast(Fixture.Open())).Message, StringComparison.Ordinal);
    }
}