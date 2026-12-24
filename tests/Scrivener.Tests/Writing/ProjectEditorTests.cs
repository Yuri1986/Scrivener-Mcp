using System.Text;
using Scrivener.Core;
using Scrivener.Core.Configuration;
using Scrivener.Core.IO;
using Scrivener.Core.Project;
using Scrivener.Core.Rtf;
using Scrivener.Core.Writing;
using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Writing;

public sealed class ProjectEditorTests : IDisposable
{
    private readonly TestProject files = new();
    private readonly ProjectWriter writer;
    private readonly ProjectEditor editor;
    private readonly ScrivenerProject project;

    public ProjectEditorTests()
    {
        var options = new ServerOptions { ProjectRoots = [files.Root], AllowWrites = true, BackupDirectory = Path.Combine(files.Root, "backups") };
        writer = new ProjectWriter(options, new WritePolicy(options, new ProjectAccess(options, new FakeProcessDetector(false))), new AtomicFileWriter());
        editor = new ProjectEditor(writer, options, new FixedClock());
        project = files.Open();
    }

    public void Dispose() => files.Dispose();

    private string[] Scrivx() => File.ReadAllText(files.ScrivxPath).Split('\n');

    /// <summary>Lines of .scrivx added and removed by an operation, without dates and ModID.</summary>
    private (string[] Removed, string[] Added) Diff(Action action)
    {
        var before = Scrivx();
        action();
        var after = Scrivx();
        return (Missing(before, after), Missing(after, before));

        static string[] Missing(string[] source, string[] other)
        {
            var rest = other.ToList();
            return [.. source.Where(l => !rest.Remove(l) && !l.Contains("Modified=", StringComparison.Ordinal))];
        }
    }

    [Fact]
    public void Synopsis_IsStoredLikeInScrivener()
    {
        editor.SetSynopsis(project, TestProject.Scene2, "First line\r\nsecond line: źdźbło\r\n");

        // LF without a final newline and without a BOM, like tests/fixtures/style/synopsis.txt.
        Assert.Equal("First line\nsecond line: źdźbło"u8, File.ReadAllBytes(files.DataFile(TestProject.Scene2, "synopsis.txt")));
        var scrivener = File.ReadAllBytes(Path.Combine(TestProject.FixturesDirectory, "style", "synopsis.txt"));
        Assert.DoesNotContain((byte)'\r', scrivener);
        Assert.NotEqual((byte)'\n', scrivener[^1]);

        editor.SetSynopsis(project, TestProject.Scene2, " ");
        Assert.False(File.Exists(files.DataFile(TestProject.Scene2, "synopsis.txt")));
        Assert.DoesNotContain($"{TestProject.Scene2}/synopsis.txt", File.ReadAllText(files.DataFile("", "docs.checksum")), StringComparison.Ordinal);
        Assert.Null(editor.SetSynopsis(project, TestProject.Scene2, "").Entry);
        Assert.Throws<ScrivenerException>(() => editor.SetSynopsis(project, TestProject.Scene2, "a\u0001"));
    }

    [Fact]
    public void Note_IsAppendedWithoutTouchingExistingBytes()
    {
        var path = files.DataFile(TestProject.Scene1, "notes.rtf");
        var old = File.ReadAllBytes(path);
        var oldText = project.ReadNotes(project.Find(TestProject.Scene1)).PlainText;

        editor.AppendNote(project, TestProject.Scene1, "Źdźbło {brace} \\backslash\n\nAfter an empty line: 🙂 日本", "Idea ż");

        var notes = project.ReadNotes(project.Find(TestProject.Scene1));
        Assert.Equal(oldText + "\n\n[2026-12-23 18:30] Idea ż\nŹdźbło {brace} \\backslash\n\nAfter an empty line: 🙂 日本", notes.PlainText);
        Assert.Contains("**[2026-12-23 18:30] Idea ż**", notes.ToMarkdown(), StringComparison.Ordinal);
        var bytes = File.ReadAllBytes(path);
        Assert.Equal(old[..^1], bytes[..(old.Length - 1)]);
        Assert.DoesNotContain(bytes, b => b > 127);
    }

    [Fact]
    public void FirstNote_TakesFontFromProject()
    {
        editor.AppendNote(project, TestProject.Scene3A, "First", null);

        var rtf = File.ReadAllText(files.DataFile(TestProject.Scene3A, "notes.rtf"));
        Assert.Contains("Sitka Small", rtf, StringComparison.Ordinal);
        Assert.Contains(@"\f0\fs20\b0", rtf, StringComparison.Ordinal);
        Assert.Equal("[2026-12-23 18:30]\nFirst", project.ReadNotes(project.Find(TestProject.Scene3A)).PlainText);
        Assert.Throws<ScrivenerException>(() => editor.AppendNote(project, TestProject.Scene3A, " \n", null));
    }

    [Fact]
    public void LabelAndStatus_ChangeOnlyTheirLines()
    {
        var (removed, added) = Diff(() => editor.SetLabel(project, TestProject.Scene1, "pov: borys"));
        Assert.Equal(["                                <LabelID>6</LabelID>"], removed);
        Assert.Equal(["                                <LabelID>7</LabelID>"], added);

        // Scene 3a has an empty <MetaData/>.
        (_, added) = Diff(() => editor.SetStatus(project, TestProject.Scene3A, "Skorygowany szkic"));
        Assert.Contains("<StatusID>3</StatusID>", string.Concat(added), StringComparison.Ordinal);
        editor.SetLabel(project, TestProject.Scene3A, "POV: Ala");
        Assert.Matches(@"<LabelID>6</LabelID>\s*<StatusID>3</StatusID>", string.Join('\n', Scrivx()));

        editor.SetLabel(project, TestProject.Scene3A, "");
        editor.SetStatus(project, TestProject.Scene3A, "");
        Assert.Null(project.Definitions.Status(project.Find(TestProject.Scene3A)));
        Assert.Contains("<MetaData/>", File.ReadAllText(files.ScrivxPath), StringComparison.Ordinal);

        Assert.Contains("POV: Borys", Assert.Throws<ScrivenerException>(() => editor.SetLabel(project, TestProject.Scene1, "Nobody")).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SameValue_DoesNotRewriteProject()
    {
        var before = File.ReadAllBytes(files.ScrivxPath);

        Assert.Null(editor.SetLabel(project, TestProject.Scene1, "POV: Ala").Entry);
        Assert.Null(editor.AddKeywords(project, TestProject.Scene1, ["Żeglarstwo"]).Entry);
        Assert.Null(editor.SetCustomMetadata(project, TestProject.Scene1, "Pora dnia", "Świt").Entry);
        Assert.Equal(before, File.ReadAllBytes(files.ScrivxPath));
    }

    [Fact]
    public void Keywords_AreAddedDefinedAndRemoved()
    {
        var result = editor.AddKeywords(project, TestProject.Scene3A, ["ŻEGLARSTWO", "new <trope> & \"quotes ł\"", "new <trope> & \"quotes ł\""]);

        Assert.Equal(["new <trope> & \"quotes ł\""], result.CreatedKeywords);
        var item = project.Find(TestProject.Scene3A);
        Assert.Equal(["retrospekcja", "Łódź Ćma", "żeglarstwo", "new <trope> & \"quotes ł\""], project.Definitions.KeywordsOf(item));
        Assert.Equal("5", project.Definitions.Keywords[0].Id);
        Assert.Contains("<Title>new &lt;trope&gt; &amp; &quot;quotes ł&quot;</Title>", File.ReadAllText(files.ScrivxPath), StringComparison.Ordinal);

        editor.RemoveKeywords(project, TestProject.Scene3A, ["Retrospekcja", "łódź ćma", "żeglarstwo", "new <trope> & \"quotes ł\""]);
        Assert.Empty(project.Find(TestProject.Scene3A).KeywordIds);
        Assert.Equal(5, project.Definitions.Keywords.Count);
        Assert.Throws<ScrivenerException>(() => editor.RemoveKeywords(project, TestProject.Scene3A, ["żeglarstwo"]));

        // An item with bookmarks: Keywords comes before Bookmarks, as in Scrivener.
        editor.AddKeywords(project, "Miejsce: Gród Żmijowy", ["żeglarstwo"]);
        Assert.Matches(@"</Keywords>\s*<Bookmarks>", string.Join('\n', Scrivx()));
    }

    [Theory]
    [InlineData("Miejsce", "New & old", "New &amp; old", "New & old")]
    [InlineData("Pora dnia", "ZMIERZCH", "3", "zmierzch")]
    [InlineData("Gotowe", "yes", "Yes", "Yes")]
    [InlineData("data akcji", "2024-03-12", "2024-03-12 00:00:00 ", "2024-03-12")]
    public void CustomMetadata_IsStoredInScrivenerFormat(string field, string value, string raw, string shown)
    {
        editor.SetCustomMetadata(project, TestProject.Scene3A, field, value);

        Assert.Contains($"<Value>{raw}", File.ReadAllText(files.ScrivxPath), StringComparison.Ordinal);
        Assert.Equal(shown, project.Definitions.CustomMetadataOf(project.Find(TestProject.Scene3A))[field]);

        editor.SetCustomMetadata(project, TestProject.Scene3A, field, "");
        Assert.Empty(project.Find(TestProject.Scene3A).CustomMetadata);
    }

    [Fact]
    public void CustomMetadata_KeepsFieldOrderAndRejectsBadValues()
    {
        editor.SetCustomMetadata(project, TestProject.Scene1, "Gotowe", "no");
        editor.SetCustomMetadata(project, TestProject.Scene1, "Gotowe", "tak");
        Assert.Equal(["dataakcji", "gotowe", "miejsce", "poradnia"], project.Find(TestProject.Scene1).CustomMetadata.Keys);

        Assert.All(
            new (string Field, string Value)[] { ("Pora dnia", "północ"), ("Gotowe", "maybe ż"), ("Data akcji", "12.03.2024"), ("Miejsce", "a\nb"), ("Missing", "x") },
            c => Assert.Throws<ScrivenerException>(() => editor.SetCustomMetadata(project, TestProject.Scene1, c.Field, c.Value)));
    }

    [Fact]
    public void EveryEdit_CanBeUndoneToOriginalBytes_AndLeavesDraftContentAlone()
    {
        var before = Files();
        editor.SetSynopsis(project, TestProject.Scene1, "a");
        editor.AppendNote(project, TestProject.Scene1, "b", "c");
        editor.SetLabel(project, TestProject.Scene1, "POV: Borys");
        editor.SetStatus(project, TestProject.Scene1, "Gotowe");
        editor.AddKeywords(project, TestProject.Scene1, ["d"]);
        editor.SetCustomMetadata(project, TestProject.Scene1, "Miejsce", "e");

        Assert.All(Files().Where(f => f.Key.EndsWith("content.rtf", StringComparison.Ordinal)), f => Assert.Equal(before[f.Key], f.Value));
        for (var i = 0; i < 6; i++)
        {
            writer.UndoLast(project);
        }

        Assert.Equal(before, Files());

        Dictionary<string, string> Files() => Directory.EnumerateFiles(files.DirectoryPath, "*", SearchOption.AllDirectories)
            .ToDictionary(f => f, f => Convert.ToBase64String(File.ReadAllBytes(f)));
    }

    /// <summary>A fixed moment; the time zone of the computer, because dates in the project are local.</summary>
    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new DateTimeOffset(new DateTime(2026, 12, 23, 18, 30, 0, DateTimeKind.Local)).ToUniversalTime();
    }
}
