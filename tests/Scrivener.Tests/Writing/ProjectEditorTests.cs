using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.IO.Services;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Services;
using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Writing;

public sealed class ProjectEditorTests : IDisposable
{
    private readonly TestProject _files = new();
    private readonly ProjectWriter _writer;
    private readonly ProjectEditor _editor;
    private readonly ScrivenerProject _project;

    public ProjectEditorTests()
    {
        var options = new ServerOptions { ProjectRoots = [_files.Root], AllowWrites = true, BackupDirectory = Path.Combine(_files.Root, "backups") };
        _writer = new ProjectWriter(options, new WritePolicy(options, new ProjectAccess(options, new FakeProcessDetector(false))), new AtomicFileWriter(), TimeProvider.System);
        _editor = new ProjectEditor(_writer, options, new FixedClock());
        _project = _files.Open();
    }

    public void Dispose() => _files.Dispose();

    private string[] Scrivx() => File.ReadAllText(_files.ScrivxPath).Split('\n');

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
        _editor.SetSynopsis(_project, TestProject.Scene2, "First line\r\nsecond line: źdźbło\r\n");

        // LF without a final newline and without a BOM, like tests/fixtures/style/synopsis.txt.
        Assert.Equal("First line\nsecond line: źdźbło"u8, File.ReadAllBytes(_files.DataFile(TestProject.Scene2, "synopsis.txt")));
        var scrivener = File.ReadAllBytes(Path.Combine(TestProject.FixturesDirectory, "style", "synopsis.txt"));
        Assert.DoesNotContain((byte)'\r', scrivener);
        Assert.NotEqual((byte)'\n', scrivener[^1]);

        _editor.SetSynopsis(_project, TestProject.Scene2, " ");
        Assert.False(File.Exists(_files.DataFile(TestProject.Scene2, "synopsis.txt")));
        Assert.DoesNotContain($"{TestProject.Scene2}/synopsis.txt", File.ReadAllText(_files.DataFile("", "docs.checksum")), StringComparison.Ordinal);
        Assert.Null(_editor.SetSynopsis(_project, TestProject.Scene2, "").Entry);
        Assert.Throws<ScrivenerException>(() => _editor.SetSynopsis(_project, TestProject.Scene2, "a\u0001"));
    }

    [Fact]
    public void Note_IsAppendedWithoutTouchingExistingBytes()
    {
        var path = _files.DataFile(TestProject.Scene1, "notes.rtf");
        var old = File.ReadAllBytes(path);
        var oldText = _project.ReadNotes(_project.Find(TestProject.Scene1)).PlainText;

        _editor.AppendNote(_project, TestProject.Scene1, "Źdźbło {brace} \\backslash\n\nAfter an empty line: 🙂 日本", "Idea ż");

        var notes = _project.ReadNotes(_project.Find(TestProject.Scene1));
        Assert.Equal(oldText + "\n\n[2026-12-23 18:30] Idea ż\nŹdźbło {brace} \\backslash\n\nAfter an empty line: 🙂 日本", notes.PlainText);
        Assert.Contains("**[2026-12-23 18:30] Idea ż**", notes.ToMarkdown(), StringComparison.Ordinal);
        var bytes = File.ReadAllBytes(path);
        Assert.Equal(old[..^1], bytes[..(old.Length - 1)]);
        Assert.DoesNotContain(bytes, b => b > 127);
    }

    [Fact]
    public void FirstNote_TakesFontFromProject()
    {
        _editor.AppendNote(_project, TestProject.Scene3A, "First", null);

        var rtf = File.ReadAllText(_files.DataFile(TestProject.Scene3A, "notes.rtf"));
        Assert.Contains("Sitka Small", rtf, StringComparison.Ordinal);
        Assert.Contains(@"\f0\fs20\b0", rtf, StringComparison.Ordinal);
        Assert.Equal("[2026-12-23 18:30]\nFirst", _project.ReadNotes(_project.Find(TestProject.Scene3A)).PlainText);
        Assert.Throws<ScrivenerException>(() => _editor.AppendNote(_project, TestProject.Scene3A, " \n", null));
    }

    [Fact]
    public void LabelAndStatus_ChangeOnlyTheirLines()
    {
        var (removed, added) = Diff(() => _editor.SetLabel(_project, TestProject.Scene1, "pov: borys"));
        Assert.Equal(["                                <LabelID>6</LabelID>"], removed);
        Assert.Equal(["                                <LabelID>7</LabelID>"], added);

        // Scene 3a has an empty <MetaData/>.
        (_, added) = Diff(() => _editor.SetStatus(_project, TestProject.Scene3A, "Skorygowany szkic"));
        Assert.Contains("<StatusID>3</StatusID>", string.Concat(added), StringComparison.Ordinal);
        _editor.SetLabel(_project, TestProject.Scene3A, "POV: Ala");
        Assert.Matches(@"<LabelID>6</LabelID>\s*<StatusID>3</StatusID>", string.Join('\n', Scrivx()));

        _editor.SetLabel(_project, TestProject.Scene3A, "");
        _editor.SetStatus(_project, TestProject.Scene3A, "");
        Assert.Null(_project.Definitions.Status(_project.Find(TestProject.Scene3A)));
        Assert.Contains("<MetaData/>", File.ReadAllText(_files.ScrivxPath), StringComparison.Ordinal);

        Assert.Contains("POV: Borys", Assert.Throws<ScrivenerException>(() => _editor.SetLabel(_project, TestProject.Scene1, "Nobody")).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SameValue_DoesNotRewriteProject()
    {
        var before = File.ReadAllBytes(_files.ScrivxPath);

        Assert.Null(_editor.SetLabel(_project, TestProject.Scene1, "POV: Ala").Entry);
        Assert.Null(_editor.AddKeywords(_project, TestProject.Scene1, ["Żeglarstwo"]).Entry);
        Assert.Null(_editor.SetCustomMetadata(_project, TestProject.Scene1, "Pora dnia", "Świt").Entry);
        Assert.Equal(before, File.ReadAllBytes(_files.ScrivxPath));
    }

    [Fact]
    public void Keywords_AreAddedDefinedAndRemoved()
    {
        var result = _editor.AddKeywords(_project, TestProject.Scene3A, ["ŻEGLARSTWO", "new <trope> & \"quotes ł\"", "new <trope> & \"quotes ł\""]);

        Assert.Equal(["new <trope> & \"quotes ł\""], result.CreatedKeywords);
        var item = _project.Find(TestProject.Scene3A);
        Assert.Equal(["retrospekcja", "Łódź Ćma", "żeglarstwo", "new <trope> & \"quotes ł\""], _project.Definitions.KeywordsOf(item));
        Assert.Equal("5", _project.Definitions.Keywords[0].Id);
        Assert.Contains("<Title>new &lt;trope&gt; &amp; &quot;quotes ł&quot;</Title>", File.ReadAllText(_files.ScrivxPath), StringComparison.Ordinal);

        _editor.RemoveKeywords(_project, TestProject.Scene3A, ["Retrospekcja", "łódź ćma", "żeglarstwo", "new <trope> & \"quotes ł\""]);
        Assert.Empty(_project.Find(TestProject.Scene3A).KeywordIds);
        Assert.Equal(5, _project.Definitions.Keywords.Count);
        Assert.Throws<ScrivenerException>(() => _editor.RemoveKeywords(_project, TestProject.Scene3A, ["żeglarstwo"]));

        // An item with bookmarks: Keywords comes before Bookmarks, as in Scrivener.
        _editor.AddKeywords(_project, "Miejsce: Gród Żmijowy", ["żeglarstwo"]);
        Assert.Matches(@"</Keywords>\s*<Bookmarks>", string.Join('\n', Scrivx()));
    }

    [Theory]
    [InlineData("Miejsce", "New & old", "New &amp; old", "New & old")]
    [InlineData("Pora dnia", "ZMIERZCH", "3", "zmierzch")]
    [InlineData("Gotowe", "yes", "Yes", "Yes")]
    [InlineData("data akcji", "2024-03-12", "2024-03-12 00:00:00 ", "2024-03-12")]
    public void CustomMetadata_IsStoredInScrivenerFormat(string field, string value, string raw, string shown)
    {
        _editor.SetCustomMetadata(_project, TestProject.Scene3A, field, value);

        Assert.Contains($"<Value>{raw}", File.ReadAllText(_files.ScrivxPath), StringComparison.Ordinal);
        Assert.Equal(shown, _project.Definitions.CustomMetadataOf(_project.Find(TestProject.Scene3A))[field]);

        _editor.SetCustomMetadata(_project, TestProject.Scene3A, field, "");
        Assert.Empty(_project.Find(TestProject.Scene3A).CustomMetadata);
    }

    [Fact]
    public void CustomMetadata_KeepsFieldOrderAndRejectsBadValues()
    {
        _editor.SetCustomMetadata(_project, TestProject.Scene1, "Gotowe", "no");
        _editor.SetCustomMetadata(_project, TestProject.Scene1, "Gotowe", "tak");
        Assert.Equal(["dataakcji", "gotowe", "miejsce", "poradnia"], _project.Find(TestProject.Scene1).CustomMetadata.Keys);

        Assert.All(
            new (string Field, string Value)[] { ("Pora dnia", "północ"), ("Gotowe", "maybe ż"), ("Data akcji", "12.03.2024"), ("Miejsce", "a\nb"), ("Missing", "x") },
            c => Assert.Throws<ScrivenerException>(() => _editor.SetCustomMetadata(_project, TestProject.Scene1, c.Field, c.Value)));
    }

    [Fact]
    public void EveryEdit_CanBeUndoneToOriginalBytes_AndLeavesDraftContentAlone()
    {
        var before = Files();
        _editor.SetSynopsis(_project, TestProject.Scene1, "a");
        _editor.AppendNote(_project, TestProject.Scene1, "b", "c");
        _editor.SetLabel(_project, TestProject.Scene1, "POV: Borys");
        _editor.SetStatus(_project, TestProject.Scene1, "Gotowe");
        _editor.AddKeywords(_project, TestProject.Scene1, ["d"]);
        _editor.SetCustomMetadata(_project, TestProject.Scene1, "Miejsce", "e");

        Assert.All(Files().Where(f => f.Key.EndsWith("content.rtf", StringComparison.Ordinal)), f => Assert.Equal(before[f.Key], f.Value));
        for (var i = 0; i < 6; i++)
        {
            _writer.UndoLast(_project);
        }

        Assert.Equal(before, Files());

        Dictionary<string, string> Files() => Directory.EnumerateFiles(_files.DirectoryPath, "*", SearchOption.AllDirectories)
            .ToDictionary(f => f, f => Convert.ToBase64String(File.ReadAllBytes(f)));
    }

    /// <summary>A fixed moment; the time zone of the computer, because dates in the project are local.</summary>
    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new DateTimeOffset(new DateTime(2026, 12, 23, 18, 30, 0, DateTimeKind.Local)).ToUniversalTime();
    }
}