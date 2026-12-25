using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.IO.Services;
using Scrivener.Core.Writing.Models;
using Scrivener.Core.Writing.Services;
using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Writing;

public sealed class ProjectWriterTests : IDisposable
{
    private const string Page = "11111111-2222-4333-8444-555555555555";
    private const string Inbox = "99999999-2222-4333-8444-555555555555";
    private const string Scrivx = "Przykład Testowy.scrivx";
    private const string Checksum = "Files/Data/docs.checksum";

    private static readonly byte[] Rtf = Encoding.ASCII.GetBytes(@"{\rtf1\ansi new}");

    private readonly TestProject _files = new();

    public static TheoryData<WriteOperation> AllOperations => [.. Enum.GetValues<WriteOperation>()];

    private string Backups => Path.Combine(_files.Root, "backups ż");

    public void Dispose() => _files.Dispose();

    private ProjectWriter Writer(IFileWriter? io = null, bool allowWrites = true, bool running = false, string? backups = null)
    {
        var options = new ServerOptions { ProjectRoots = [_files.Root], AllowWrites = allowWrites, BackupDirectory = backups ?? Backups };
        return new TestServices(options, io, new FakeProcessDetector(running)).Get<ProjectWriter>();
    }

    private IReadOnlyList<ChangeEntry> History() =>
        new TestServices(new ServerOptions { ProjectRoots = [_files.Root], AllowWrites = true, BackupDirectory = Backups }).Get<ChangeHistory>().History(_files.Open());

    private static ChangeRequest Request(WriteOperation operation, string id = TestProject.Scene1) =>
        new("test", operation, id, "document", "field", "before", "after ąę");

    private static string Data(string id, string file) => $"Files/Data/{id}/{file}";

    private ChangeEntry? SetSynopsis(ProjectWriter writer, string text) => writer.Apply(
        _files.Open(), Request(WriteOperation.SetSynopsis),
        p => p.Write(Data(TestProject.Scene1, "synopsis.txt"), Encoding.UTF8.GetBytes(text)));

    private ChangeEntry? CreatePage(ProjectWriter writer) => writer.Apply(_files.Open(), Request(WriteOperation.CreatePage, Page), p =>
    {
        EditBinder(p, x => x.Root!.Element("Binder")!.Add(Item(Inbox, "Folder", "Claude Folder", Item(Page, "Text", "New page ż"))));
        p.Write(Data(Page, "content.rtf"), Rtf);
    });

    private static XElement Item(string id, string type, string title, params XElement[] children) => new(
        "BinderItem", new XAttribute("UUID", id), new XAttribute("Type", type), new XElement("Title", title), new XElement("Children", children));

    private static XElement Find(XDocument xml, string id) => xml.Descendants("BinderItem").Single(i => (string?)i.Attribute("UUID") == id);

    private static void EditBinder(ChangePlan plan, Action<XDocument> edit)
    {
        using var input = new MemoryStream(plan.Read(Scrivx)!);
        var xml = XDocument.Load(input);
        edit(xml);
        using var output = new MemoryStream();
        xml.Save(output);
        plan.Write(Scrivx, output.ToArray());
    }

    private Dictionary<string, string> State() => Directory.EnumerateFileSystemEntries(_files.DirectoryPath, "*", SearchOption.AllDirectories)
        .ToDictionary(
            f => Path.GetRelativePath(_files.DirectoryPath, f).Replace('\\', '/'),
            f => File.Exists(f) ? Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f))) : "directory");

    private void AssertDenied(string expected, Action action)
    {
        var before = State();
        var message = Assert.Throws<ScrivenerException>(action).Message;
        Assert.StartsWith("Write refused", message, StringComparison.Ordinal);
        Assert.Contains(expected, message, StringComparison.Ordinal);
        Assert.Equal(before, State());
    }

    [Fact]
    public void Synopsis_ChangesOnlyItsFileChecksumAndIndex_AndUndoRestoresEveryByte()
    {
        var before = State();
        var oldLines = File.ReadAllLines(Path.Combine(_files.DirectoryPath, Checksum));
        var writer = Writer();

        var entry = SetSynopsis(writer, "New synopsis: źdźbło")!;

        var after = State();
        Assert.Equal(
            [Data(TestProject.Scene1, "synopsis.txt"), Checksum, "Files/search.indexes"],
            after.Where(f => before[f.Key] != f.Value).Select(f => f.Key).Order(StringComparer.Ordinal));
        var newLines = File.ReadAllLines(Path.Combine(_files.DirectoryPath, Checksum));
        var synopsis = File.ReadAllBytes(_files.DataFile(TestProject.Scene1, "synopsis.txt"));
#pragma warning disable CA5350 // Scrivener's format uses SHA-1.
        Assert.Contains($"{TestProject.Scene1}/synopsis.txt={Convert.ToHexStringLower(SHA1.HashData(synopsis))}", newLines);
#pragma warning restore CA5350
        Assert.Equal(1, oldLines.Zip(newLines).Count(p => p.First != p.Second));
        Assert.Equal(oldLines.Length, newLines.Length);

        var backup = Path.Combine(Assert.Single(Directory.GetDirectories(Backups)), entry.Backup);
        Assert.True(File.Exists(Path.Combine(backup, Scrivx)));
        Assert.True(File.Exists(Path.Combine(backup, "Files", "Data", TestProject.Scene1, "synopsis.txt")));
        Assert.Equal("after ąę", Assert.Single(History()).After);

        Assert.Equal(entry.Id, writer.UndoLast(_files.Open()).Undoes);
        Assert.Equal(before, State());
        Assert.Contains("There is no change", Assert.Throws<ScrivenerException>(() => writer.UndoLast(_files.Open())).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void UnchangedContent_WritesNothing()
    {
        var current = File.ReadAllText(_files.DataFile(TestProject.Scene1, "synopsis.txt"));

        Assert.Null(SetSynopsis(Writer(), current));
        Assert.Empty(History());
    }

    [Theory]
    [MemberData(nameof(AllOperations))]
    public void DraftContent_IsRefusedForEveryOperation(WriteOperation operation)
    {
        foreach (var content in new[] { Rtf, null })
        {
            AssertDenied("in the manuscript", () => Writer().Apply(
                _files.Open(), Request(operation), p => p.Write(Data(TestProject.Scene1, "content.rtf"), content)));
        }
    }

    [Theory]
    [MemberData(nameof(AllOperations))]
    public void OtherProjectFiles_AreRefusedForEveryOperation(WriteOperation operation)
    {
        string[] paths =
        [
            Data(TestProject.Scene1, "content.comments"), Data(TestProject.Scene1, "content.RTF"), Data(TestProject.Scene1, "../x.txt"),
            Data(Page, "content.rtf"), "Files/user.lock", "Files/search.indexes", "Files/binder.autosave", "../beside.txt", "Other.scrivx",
        ];
        foreach (var path in paths)
        {
            AssertDenied("", () => Writer().Apply(_files.Open(), Request(operation), p => p.Write(path, Rtf)));
        }

        Assert.False(File.Exists(Path.Combine(_files.Root, "beside.txt")));
    }

    [Theory]
    [InlineData("title")]
    [InlineData("type")]
    [InlineData("compile")]
    [InlineData("removal")]
    [InlineData("move")]
    [InlineData("order")]
    [InlineData("new in Draft")]
    [InlineData("new at the top level")]
    [InlineData("new folder posing as Draft")]
    [InlineData("duplicate")]
    [InlineData("definition")]
    [InlineData("scene moved to Claude Folder")]
    public void ForbiddenBinderChanges_AreRefused(string change)
    {
        foreach (var operation in Enum.GetValues<WriteOperation>())
        {
            AssertDenied("", () => Writer().Apply(_files.Open(), Request(operation), p => EditBinder(p, Edit)));
        }

        void Edit(XDocument xml)
        {
            var binder = xml.Root!.Element("Binder")!;
            var scene = Find(xml, TestProject.Scene1);
            var draft = binder.Elements().First();
            switch (change)
            {
                case "title": scene.Element("Title")!.Value = "Other"; break;
                case "type": draft.Attribute("Type")!.Value = "Folder"; break;
                case "compile": scene.Descendants("IncludeInCompile").First().Remove(); break;
                case "removal": scene.Remove(); break;
                case "move": scene.Remove(); draft.Element("Children")!.Add(scene); break;
                case "order": draft.Remove(); binder.Add(draft); break;
                case "new in Draft": draft.Element("Children")!.Add(Item(Page, "Text", "New")); break;
                case "new at the top level": binder.Add(Item(Page, "Text", "New")); break;
                case "new folder posing as Draft": binder.Add(Item(Page, "DraftFolder", "Claude Folder")); break;
                case "duplicate": binder.Add(Item(TestProject.Scene1, "Folder", "Claude Folder")); break;
                case "definition": xml.Descendants("Keyword").First().Remove(); break;
                case "scene moved to Claude Folder": scene.Remove(); binder.Add(Item(Inbox, "Folder", "Claude Folder", scene)); break;
            }
        }
    }

    [Fact]
    public void ClosedProjectAndAllowWrites_AreRequired()
    {
        AssertDenied("AllowWrites", () => SetSynopsis(Writer(allowWrites: false), "x"));

        var userLock = Path.Combine(_files.DirectoryPath, "Files", "user.lock");
        File.WriteAllText(userLock, "[General]");
        AssertDenied("open in Scrivener", () => SetSynopsis(Writer(running: true), "x"));
        AssertDenied("user.lock", () => SetSynopsis(Writer(), "x"));
        AssertDenied("user.lock", () => Writer().UndoLast(_files.Open()));
        File.Delete(userLock);

        var version = Path.Combine(_files.DirectoryPath, "Files", "version.txt");
        File.WriteAllText(version, "24");
        AssertDenied("version", () => SetSynopsis(Writer(), "x"));
        File.WriteAllText(version, "23");

        Assert.Contains("BackupDirectory", Assert.Throws<ScrivenerException>(
            () => SetSynopsis(Writer(backups: Path.Combine(_files.DirectoryPath, "backups")), "x")).Message, StringComparison.Ordinal);
        Assert.NotNull(SetSynopsis(Writer(running: true), "x"));
    }

    [Fact]
    public void ProjectOpenedDuringOperation_StopsBeforeFirstByte() => AssertDenied("user.lock", () =>
    {
        var userLock = Path.Combine(_files.DirectoryPath, "Files", "user.lock");
        try
        {
            Writer().Apply(_files.Open(), Request(WriteOperation.SetSynopsis), p =>
            {
                p.Write(Data(TestProject.Scene1, "synopsis.txt"), Rtf);
                File.WriteAllText(userLock, "[General]");
            });
        }
        finally
        {
            File.Delete(userLock);
        }
    });

    [Fact]
    public void Notes_CanOnlyGrow()
    {
        var path = Data(TestProject.Scene1, "notes.rtf");
        AssertDenied("appended to", () => Writer().Apply(_files.Open(), Request(WriteOperation.AppendNote), p => p.Write(path, Rtf)));
        AssertDenied("", () => Writer().Apply(_files.Open(), Request(WriteOperation.AppendNote), p => p.Write(path, null)));

        var old = _files.Open().ReadNotes(_files.Open().Find(TestProject.Scene1)).PlainText;
        Writer().Apply(_files.Open(), Request(WriteOperation.AppendNote), p =>
        {
            var text = Encoding.Latin1.GetString(p.Read(path)!);
            p.Write(path, Encoding.Latin1.GetBytes(text.Insert(text.LastIndexOf('}'), @"\par addition")));
        });
        Assert.Equal(old + "\naddition", _files.Open().ReadNotes(_files.Open().Find(TestProject.Scene1)).PlainText);
    }

    [Fact]
    public void Page_CanBeCreatedUpdatedAndUndone_ButForeignDocumentsCannot()
    {
        var before = State();
        var writer = Writer();
        CreatePage(writer);

        Assert.Equal("Claude Folder/New page ż", _files.Open().Find(Page).Path);
        Assert.True(Directory.Exists(Path.Combine(_files.DirectoryPath, "Files", "Data", Inbox)));

        var updated = Encoding.ASCII.GetBytes(@"{\rtf1\ansi second}");
        Assert.NotNull(writer.Apply(_files.Open(), Request(WriteOperation.UpdatePage, Page), p => p.Write(Data(Page, "content.rtf"), updated)));
        AssertDenied("is not among", () => writer.Apply(
            _files.Open(), Request(WriteOperation.PullFromWiki, Page), p => p.Write(Data(Page, "content.rtf"), Rtf)));
        AssertDenied("is not among", () => Writer(backups: Path.Combine(_files.Root, "empty journal")).Apply(
            _files.Open(), Request(WriteOperation.UpdatePage, Page), p => p.Write(Data(Page, "content.rtf"), Rtf)));
        var research = _files.Open().Find("Nowy dokument ą").Id;
        AssertDenied("is not among", () => writer.Apply(
            _files.Open(), Request(WriteOperation.UpdatePage, research), p => p.Write(Data(research, "content.rtf"), Rtf)));

        writer.UndoLast(_files.Open());
        Assert.Equal("new", _files.Open().ReadContent(_files.Open().Find(Page)).PlainText);
        writer.UndoLast(_files.Open());
        Assert.Equal(before, State());
    }

    [Fact]
    public void Undo_RefusesWhenAuthorChangedTheFileLater()
    {
        var writer = Writer();
        SetSynopsis(writer, "first");
        File.WriteAllText(_files.DataFile(TestProject.Scene1, "synopsis.txt"), "manual change by the author ę");
        var before = State();

        Assert.Contains("Not undone", Assert.Throws<ScrivenerException>(() => writer.UndoLast(_files.Open())).Message, StringComparison.Ordinal);
        Assert.Equal(before, State());
    }

    [Fact]
    public void Undo_RefusesWhenNewPageGotMoreFiles()
    {
        var writer = Writer();
        CreatePage(writer);
        File.WriteAllText(_files.DataFile(Page, "notes.rtf"), "x");

        Assert.Contains("notes.rtf", Assert.Throws<ScrivenerException>(() => writer.UndoLast(_files.Open())).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void FailedWrite_IsRolledBack(int failingWrite)
    {
        var before = State();
        foreach (var corrupt in new[] { false, true })
        {
            var message = Assert.Throws<ScrivenerException>(() => CreatePage(Writer(new FaultyWriter(failingWrite, corrupt)))).Message;

            Assert.Contains("rolled back", message, StringComparison.Ordinal);
            Assert.Equal(before, State());
            Assert.Empty(History());
        }
    }

    [Fact]
    public void InterruptedWrite_IsRolledBackBeforeNextChange()
    {
        var before = State();
        var message = Assert.Throws<ScrivenerException>(() => CreatePage(Writer(new FaultyWriter(2, corrupt: false, permanent: true)))).Message;
        Assert.Contains("Backup of the files from before the change", message, StringComparison.Ordinal);
        Assert.NotEqual(before, State());

        var writer = Writer();
        SetSynopsis(writer, "after the crash");
        writer.UndoLast(_files.Open());

        Assert.Equal(before, State());
    }

    [Fact]
    public void ConcurrentServer_IsRefused() => Writer().Apply(_files.Open(), Request(WriteOperation.SetSynopsis), p =>
    {
        Assert.Contains("Another server process", Assert.Throws<ScrivenerException>(() => SetSynopsis(Writer(), "x")).Message, StringComparison.Ordinal);
        p.Write(Data(TestProject.Scene1, "synopsis.txt"), Rtf);
    });

    [WindowsOnlyFact]
    public async Task AtomicWrite_WaitsForShortLock()
    {
        var path = Path.Combine(_files.Root, "locked.txt");
        await File.WriteAllTextAsync(path, "old", TestContext.Current.CancellationToken);
        var blocker = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var write = Task.Run(() => new AtomicFileWriter(TestParts.Retry).Write(path, Rtf), TestContext.Current.CancellationToken);
        await Task.Delay(300, TestContext.Current.CancellationToken);
        Assert.False(write.IsCompleted);
        await blocker.DisposeAsync();
        await write;

        Assert.Equal(Rtf, await File.ReadAllBytesAsync(path, TestContext.Current.CancellationToken));
        Assert.Empty(Directory.GetFiles(_files.Root, "*.tmp"));
    }

    /// <summary>Breaks the n-th write: with an exception or silently, with wrong content.</summary>
    private sealed class FaultyWriter : IFileWriter
    {
        private readonly int _failingWrite;
        private readonly bool _corrupt;
        private readonly bool _permanent;
        private readonly AtomicFileWriter _inner = new(TestParts.Retry);
        private int _count;

        public FaultyWriter(int failingWrite, bool corrupt, bool permanent = false)
        {
            _failingWrite = failingWrite;
            _corrupt = corrupt;
            _permanent = permanent;
        }

        public void Write(string path, byte[] content)
        {
            _count++;
            if (_count == _failingWrite && _corrupt)
            {
                _inner.Write(path, [.. content, 0]);
                return;
            }

            if (_count == _failingWrite || (_permanent && _count > _failingWrite))
            {
                throw new IOException("Disk full");
            }

            _inner.Write(path, content);
        }

        public void Delete(string path)
        {
            if (_permanent)
            {
                throw new IOException("Disk full");
            }

            _inner.Delete(path);
        }
    }
}