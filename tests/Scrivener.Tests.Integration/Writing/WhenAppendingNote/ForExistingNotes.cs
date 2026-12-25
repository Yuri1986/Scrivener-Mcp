using Scrivener.Tests.Common.Project.Services;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Writing.WhenAppendingNote;

public sealed class ForExistingNotes : ProjectEditorTestBase
{
    [Test]
    public async Task KeepsExistingBytes()
    {
        var path = Fixture.DataFile(TestProject.Scene1, "notes.rtf");
        var old = File.ReadAllBytes(path);
        var oldText = Opened.ReadNotes(Opened.Find(TestProject.Scene1)).PlainText;

        Editor.AppendNote(Opened, TestProject.Scene1, "Źdźbło {brace} \\backslash\n\nAfter an empty line: 🙂 日本", "Idea ż");

        var notes = Opened.ReadNotes(Opened.Find(TestProject.Scene1));
        await Assert.That(notes.PlainText).IsEqualTo(oldText + "\n\n[2026-12-23 18:30] Idea ż\nŹdźbło {brace} \\backslash\n\nAfter an empty line: 🙂 日本");
        await Assert.That(notes.ToMarkdown()).Contains("**[2026-12-23 18:30] Idea ż**");
        var bytes = File.ReadAllBytes(path);
        await Assert.That(bytes[..(old.Length - 1)]).IsEquivalentTo(old[..^1], CollectionOrdering.Matching);
        await Assert.That(bytes).DoesNotContain(b => b > 127);
    }
}