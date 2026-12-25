using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenAppendingNote;

public sealed class ForFirstNote : ProjectEditorTestBase
{
    [Fact]
    public void TakesFontFromProject()
    {
        Editor.AppendNote(Opened, TestProject.Scene3A, "First", null);

        var rtf = File.ReadAllText(Fixture.DataFile(TestProject.Scene3A, "notes.rtf"));
        Assert.Contains("Sitka Small", rtf, StringComparison.Ordinal);
        Assert.Contains(@"\f0\fs20\b0", rtf, StringComparison.Ordinal);
        Assert.Equal("[2026-12-23 18:30]\nFirst", Opened.ReadNotes(Opened.Find(TestProject.Scene3A)).PlainText);
        Assert.Throws<ScrivenerException>(() => Editor.AppendNote(Opened, TestProject.Scene3A, " \n", null));
    }
}