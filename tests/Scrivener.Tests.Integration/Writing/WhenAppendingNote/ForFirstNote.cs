using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenAppendingNote;

public sealed class ForFirstNote : ProjectEditorTestBase
{
    [Test]
    public async Task TakesFontFromProject()
    {
        Editor.AppendNote(Opened, TestProject.Scene3A, "First", null);

        var rtf = File.ReadAllText(Fixture.DataFile(TestProject.Scene3A, "notes.rtf"));
        await Assert.That(rtf).Contains("Sitka Small");
        await Assert.That(rtf).Contains(@"\f0\fs20\b0");
        await Assert.That(Opened.ReadNotes(Opened.Find(TestProject.Scene3A)).PlainText).IsEqualTo("[2026-12-23 18:30]\nFirst");
        Assert.Throws<ScrivenerException>(() => Editor.AppendNote(Opened, TestProject.Scene3A, " \n", null));
    }
}