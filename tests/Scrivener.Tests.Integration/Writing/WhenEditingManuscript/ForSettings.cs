using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;

namespace Scrivener.Tests.Integration.Writing.WhenEditingManuscript;

/// <summary>The manuscript has a setting of its own, which adds to AllowWrites and does not replace it.</summary>
public sealed class ForSettings : ManuscriptTestBase
{
    [Test]
    [Arguments(false, false, "AllowManuscriptEdits=false")]
    [Arguments(true, false, "AllowManuscriptEdits=false")]
    [Arguments(false, true, "AllowWrites=false")]
    public async Task OneOfThemMissing_IsRefused(bool allowWrites, bool allowManuscriptEdits, string expected)
    {
        var before = State();
        var editor = EditorWith(new ServerOptions
        {
            ProjectRoots = [Fixture.Root],
            AllowWrites = allowWrites,
            AllowManuscriptEdits = allowManuscriptEdits,
            BackupDirectory = Fixture.BackupDirectory,
        });

        await Assert.That(Assert.Throws<ScrivenerException>(() => editor.Edit(Opened, Scene, Passage, "x")).Message).Contains(expected);
        await Assert.That(State()).IsEquivalentTo(before);
    }

    [Test]
    public async Task TurnedOffAgain_RefusesTheUndoToo()
    {
        Manuscript.Edit(Opened, Scene, "Ala", "Ola");
        var before = State();

        // The writer of the base class has AllowWrites only.
        await Assert.That(Assert.Throws<ScrivenerException>(() => Writer.UndoLast(Opened)).Message).Contains("AllowManuscriptEdits=false");
        await Assert.That(State()).IsEquivalentTo(before);
    }

    /// <summary>The author's other documents stay out of reach, also with both settings on.</summary>
    [Test]
    [Arguments("Miejsce: Gród Żmijowy")]
    [Arguments("Do usunięcia")]
    public async Task DocumentOutsideManuscript_IsRefused(string document)
    {
        var before = State();

        await Assert.That(Assert.Throws<ScrivenerException>(() => Manuscript.Edit(Opened, document, "a", "b")).Message).Contains("not in the manuscript");
        await Assert.That(State()).IsEquivalentTo(before);
    }

    [Test]
    public async Task ProjectOpenInScrivener_IsRefused()
    {
        File.WriteAllText(Path.Combine(Fixture.DirectoryPath, "Files", "user.lock"), "[General]");

        await Assert.That(Assert.Throws<ScrivenerException>(() => Manuscript.Edit(Opened, Scene, "Ala", "Ola")).Message).Contains("user.lock");
        await Assert.That(TextOf(Scene)).Contains("Ala");
    }

    [Test]
    public async Task DocumentWithoutText_IsRefused() => await Assert.That(
        Assert.Throws<ScrivenerException>(() => Manuscript.Edit(Opened, "Scena 4: Pusta", "a", "b")).Message).Contains("has no text yet");
}