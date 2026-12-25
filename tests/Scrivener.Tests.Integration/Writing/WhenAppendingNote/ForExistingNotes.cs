using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenAppendingNote;

public sealed class ForExistingNotes : ProjectEditorTestBase
{
    [Fact]
    public void KeepsExistingBytes()
    {
        var path = Fixture.DataFile(TestProject.Scene1, "notes.rtf");
        var old = File.ReadAllBytes(path);
        var oldText = Opened.ReadNotes(Opened.Find(TestProject.Scene1)).PlainText;

        Editor.AppendNote(Opened, TestProject.Scene1, "Źdźbło {brace} \\backslash\n\nAfter an empty line: 🙂 日本", "Idea ż");

        var notes = Opened.ReadNotes(Opened.Find(TestProject.Scene1));
        Assert.Equal(oldText + "\n\n[2026-12-23 18:30] Idea ż\nŹdźbło {brace} \\backslash\n\nAfter an empty line: 🙂 日本", notes.PlainText);
        Assert.Contains("**[2026-12-23 18:30] Idea ż**", notes.ToMarkdown(), StringComparison.Ordinal);
        var bytes = File.ReadAllBytes(path);
        Assert.Equal(old[..^1], bytes[..(old.Length - 1)]);
        Assert.DoesNotContain(bytes, b => b > 127);
    }
}