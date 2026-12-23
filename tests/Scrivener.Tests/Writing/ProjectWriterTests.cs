using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using Scrivener.Core;
using Scrivener.Core.Configuration;
using Scrivener.Core.IO;
using Scrivener.Core.Project;
using Scrivener.Core.Writing;
using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Writing;

public sealed class ProjectWriterTests : IDisposable
{
    private const string Page = "11111111-2222-4333-8444-555555555555";
    private const string Inbox = "99999999-2222-4333-8444-555555555555";
    private const string Scrivx = "Przykład Testowy.scrivx";
    private const string Checksum = "Files/Data/docs.checksum";

    private static readonly byte[] Rtf = Encoding.ASCII.GetBytes(@"{\rtf1\ansi nowa}");

    private readonly TestProject files = new();

    public static TheoryData<WriteOperation> AllOperations => [.. Enum.GetValues<WriteOperation>()];

    private string Backups => Path.Combine(files.Root, "kopie żółte");

    public void Dispose() => files.Dispose();

    private ProjectWriter Writer(IFileWriter? io = null, bool allowWrites = true, bool running = false, string? backups = null)
    {
        var options = new ServerOptions { ProjectRoots = [files.Root], AllowWrites = allowWrites, BackupDirectory = backups ?? Backups };
        return new ProjectWriter(options, new WritePolicy(options, new ProjectAccess(options, new FakeProcessDetector(running))), io ?? new AtomicFileWriter());
    }

    private static ChangeRequest Request(WriteOperation operation, string id = TestProject.Scene1) =>
        new("test", operation, id, "dokument", "pole", "było", "jest ąę");

    private static string Data(string id, string file) => $"Files/Data/{id}/{file}";

    private ChangeEntry? SetSynopsis(ProjectWriter writer, string text) => writer.Apply(
        files.Open(), Request(WriteOperation.SetSynopsis),
        p => p.Write(Data(TestProject.Scene1, "synopsis.txt"), Encoding.UTF8.GetBytes(text)));

    private ChangeEntry? CreatePage(ProjectWriter writer) => writer.Apply(files.Open(), Request(WriteOperation.CreatePage, Page), p =>
    {
        EditBinder(p, x => x.Root!.Element("Binder")!.Add(Item(Inbox, "Folder", "Od Claude", Item(Page, "Text", "Nowa strona ż"))));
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

    private Dictionary<string, string> State() => Directory.EnumerateFileSystemEntries(files.DirectoryPath, "*", SearchOption.AllDirectories)
        .ToDictionary(
            f => Path.GetRelativePath(files.DirectoryPath, f).Replace('\\', '/'),
            f => File.Exists(f) ? Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f))) : "katalog");

    private void AssertDenied(string expected, Action action)
    {
        var before = State();
        var message = Assert.Throws<ScrivenerException>(action).Message;
        Assert.StartsWith("Odmowa zapisu", message, StringComparison.Ordinal);
        Assert.Contains(expected, message, StringComparison.Ordinal);
        Assert.Equal(before, State());
    }

    [Fact]
    public void Synopsis_ChangesOnlyItsFileChecksumAndIndex_AndUndoRestoresEveryByte()
    {
        var before = State();
        var oldLines = File.ReadAllLines(Path.Combine(files.DirectoryPath, Checksum));
        var writer = Writer();

        var entry = SetSynopsis(writer, "Nowa synopsa: źdźbło")!;

        var after = State();
        Assert.Equal(
            [Data(TestProject.Scene1, "synopsis.txt"), Checksum, "Files/search.indexes"],
            after.Where(f => before[f.Key] != f.Value).Select(f => f.Key).Order(StringComparer.Ordinal));
        var newLines = File.ReadAllLines(Path.Combine(files.DirectoryPath, Checksum));
        var synopsis = File.ReadAllBytes(files.DataFile(TestProject.Scene1, "synopsis.txt"));
#pragma warning disable CA5350 // Format Scrivenera używa SHA-1.
        Assert.Contains($"{TestProject.Scene1}/synopsis.txt={Convert.ToHexStringLower(SHA1.HashData(synopsis))}", newLines);
#pragma warning restore CA5350
        Assert.Equal(1, oldLines.Zip(newLines).Count(p => p.First != p.Second));
        Assert.Equal(oldLines.Length, newLines.Length);

        var backup = Path.Combine(Assert.Single(Directory.GetDirectories(Backups)), entry.Backup);
        Assert.True(File.Exists(Path.Combine(backup, Scrivx)));
        Assert.True(File.Exists(Path.Combine(backup, "Files", "Data", TestProject.Scene1, "synopsis.txt")));
        Assert.Equal("jest ąę", Assert.Single(writer.History(files.Open())).After);

        Assert.Equal(entry.Id, writer.UndoLast(files.Open()).Undoes);
        Assert.Equal(before, State());
        Assert.Contains("Nie ma zmiany", Assert.Throws<ScrivenerException>(() => writer.UndoLast(files.Open())).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void UnchangedContent_WritesNothing()
    {
        var current = File.ReadAllText(files.DataFile(TestProject.Scene1, "synopsis.txt"));

        Assert.Null(SetSynopsis(Writer(), current));
        Assert.Empty(Writer().History(files.Open()));
    }

    [Theory]
    [MemberData(nameof(AllOperations))]
    public void DraftContent_IsRefusedForEveryOperation(WriteOperation operation)
    {
        foreach (var content in new[] { Rtf, null })
        {
            AssertDenied("manuskrypcie", () => Writer().Apply(
                files.Open(), Request(operation), p => p.Write(Data(TestProject.Scene1, "content.rtf"), content)));
        }
    }

    [Theory]
    [MemberData(nameof(AllOperations))]
    public void OtherProjectFiles_AreRefusedForEveryOperation(WriteOperation operation)
    {
        string[] paths =
        [
            Data(TestProject.Scene1, "content.comments"), Data(TestProject.Scene1, "content.RTF"), Data(TestProject.Scene1, "../x.txt"),
            Data(Page, "content.rtf"), "Files/user.lock", "Files/search.indexes", "Files/binder.autosave", "../obok.txt", "Inny.scrivx",
        ];
        foreach (var path in paths)
        {
            AssertDenied("", () => Writer().Apply(files.Open(), Request(operation), p => p.Write(path, Rtf)));
        }

        Assert.False(File.Exists(Path.Combine(files.Root, "obok.txt")));
    }

    [Theory]
    [InlineData("tytuł")]
    [InlineData("typ")]
    [InlineData("kompilacja")]
    [InlineData("usunięcie")]
    [InlineData("przeniesienie")]
    [InlineData("kolejność")]
    [InlineData("nowy w Draft")]
    [InlineData("nowy na głównym poziomie")]
    [InlineData("nowy folder udający Draft")]
    [InlineData("duplikat")]
    [InlineData("definicja")]
    [InlineData("scena przeniesiona do Od Claude")]
    public void ForbiddenBinderChanges_AreRefused(string change)
    {
        foreach (var operation in Enum.GetValues<WriteOperation>())
        {
            AssertDenied("", () => Writer().Apply(files.Open(), Request(operation), p => EditBinder(p, Edit)));
        }

        void Edit(XDocument xml)
        {
            var binder = xml.Root!.Element("Binder")!;
            var scene = Find(xml, TestProject.Scene1);
            var draft = binder.Elements().First();
            switch (change)
            {
                case "tytuł": scene.Element("Title")!.Value = "Inny"; break;
                case "typ": draft.Attribute("Type")!.Value = "Folder"; break;
                case "kompilacja": scene.Descendants("IncludeInCompile").First().Remove(); break;
                case "usunięcie": scene.Remove(); break;
                case "przeniesienie": scene.Remove(); draft.Element("Children")!.Add(scene); break;
                case "kolejność": draft.Remove(); binder.Add(draft); break;
                case "nowy w Draft": draft.Element("Children")!.Add(Item(Page, "Text", "Nowa")); break;
                case "nowy na głównym poziomie": binder.Add(Item(Page, "Text", "Nowa")); break;
                case "nowy folder udający Draft": binder.Add(Item(Page, "DraftFolder", "Od Claude")); break;
                case "duplikat": binder.Add(Item(TestProject.Scene1, "Folder", "Od Claude")); break;
                case "definicja": xml.Descendants("Keyword").First().Remove(); break;
                case "scena przeniesiona do Od Claude": scene.Remove(); binder.Add(Item(Inbox, "Folder", "Od Claude", scene)); break;
            }
        }
    }

    [Fact]
    public void ClosedProjectAndAllowWrites_AreRequired()
    {
        AssertDenied("AllowWrites", () => SetSynopsis(Writer(allowWrites: false), "x"));

        var userLock = Path.Combine(files.DirectoryPath, "Files", "user.lock");
        File.WriteAllText(userLock, "[General]");
        AssertDenied("otwarty w Scrivenerze", () => SetSynopsis(Writer(running: true), "x"));
        AssertDenied("user.lock", () => SetSynopsis(Writer(), "x"));
        AssertDenied("user.lock", () => Writer().UndoLast(files.Open()));
        File.Delete(userLock);

        var version = Path.Combine(files.DirectoryPath, "Files", "version.txt");
        File.WriteAllText(version, "24");
        AssertDenied("wersja", () => SetSynopsis(Writer(), "x"));
        File.WriteAllText(version, "23");

        Assert.Contains("BackupDirectory", Assert.Throws<ScrivenerException>(
            () => SetSynopsis(Writer(backups: Path.Combine(files.DirectoryPath, "kopie")), "x")).Message, StringComparison.Ordinal);
        Assert.NotNull(SetSynopsis(Writer(running: true), "x"));
    }

    [Fact]
    public void ProjectOpenedDuringOperation_StopsBeforeFirstByte() => AssertDenied("user.lock", () =>
    {
        var userLock = Path.Combine(files.DirectoryPath, "Files", "user.lock");
        try
        {
            Writer().Apply(files.Open(), Request(WriteOperation.SetSynopsis), p =>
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
        AssertDenied("dopisywać", () => Writer().Apply(files.Open(), Request(WriteOperation.AppendNote), p => p.Write(path, Rtf)));
        AssertDenied("", () => Writer().Apply(files.Open(), Request(WriteOperation.AppendNote), p => p.Write(path, null)));

        var old = files.Open().ReadNotes(files.Open().Find(TestProject.Scene1)).PlainText;
        Writer().Apply(files.Open(), Request(WriteOperation.AppendNote), p =>
        {
            var text = Encoding.Latin1.GetString(p.Read(path)!);
            p.Write(path, Encoding.Latin1.GetBytes(text.Insert(text.LastIndexOf('}'), @"\par dopisek")));
        });
        Assert.Equal(old + "\ndopisek", files.Open().ReadNotes(files.Open().Find(TestProject.Scene1)).PlainText);
    }

    [Fact]
    public void Page_CanBeCreatedUpdatedAndUndone_ButForeignDocumentsCannot()
    {
        var before = State();
        var writer = Writer();
        CreatePage(writer);

        Assert.Equal("Od Claude/Nowa strona ż", files.Open().Find(Page).Path);
        Assert.True(Directory.Exists(Path.Combine(files.DirectoryPath, "Files", "Data", Inbox)));

        var updated = Encoding.ASCII.GetBytes(@"{\rtf1\ansi druga}");
        Assert.NotNull(writer.Apply(files.Open(), Request(WriteOperation.UpdatePage, Page), p => p.Write(Data(Page, "content.rtf"), updated)));
        AssertDenied("nie należy", () => writer.Apply(
            files.Open(), Request(WriteOperation.PullFromWiki, Page), p => p.Write(Data(Page, "content.rtf"), Rtf)));
        AssertDenied("nie należy", () => Writer(backups: Path.Combine(files.Root, "pusty dziennik")).Apply(
            files.Open(), Request(WriteOperation.UpdatePage, Page), p => p.Write(Data(Page, "content.rtf"), Rtf)));
        var research = files.Open().Find("Nowy dokument ą").Id;
        AssertDenied("nie należy", () => writer.Apply(
            files.Open(), Request(WriteOperation.UpdatePage, research), p => p.Write(Data(research, "content.rtf"), Rtf)));

        writer.UndoLast(files.Open());
        Assert.Equal("nowa", files.Open().ReadContent(files.Open().Find(Page)).PlainText);
        writer.UndoLast(files.Open());
        Assert.Equal(before, State());
    }

    [Fact]
    public void Undo_RefusesWhenAuthorChangedTheFileLater()
    {
        var writer = Writer();
        SetSynopsis(writer, "pierwsza");
        File.WriteAllText(files.DataFile(TestProject.Scene1, "synopsis.txt"), "ręczna zmiana autora");
        var before = State();

        Assert.Contains("Nie cofnięto", Assert.Throws<ScrivenerException>(() => writer.UndoLast(files.Open())).Message, StringComparison.Ordinal);
        Assert.Equal(before, State());
    }

    [Fact]
    public void Undo_RefusesWhenNewPageGotMoreFiles()
    {
        var writer = Writer();
        CreatePage(writer);
        File.WriteAllText(files.DataFile(Page, "notes.rtf"), "x");

        Assert.Contains("notes.rtf", Assert.Throws<ScrivenerException>(() => writer.UndoLast(files.Open())).Message, StringComparison.Ordinal);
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

            Assert.Contains("wycofany", message, StringComparison.Ordinal);
            Assert.Equal(before, State());
            Assert.Empty(Writer().History(files.Open()));
        }
    }

    [Fact]
    public void InterruptedWrite_IsRolledBackBeforeNextChange()
    {
        var before = State();
        var message = Assert.Throws<ScrivenerException>(() => CreatePage(Writer(new FaultyWriter(2, corrupt: false, permanent: true)))).Message;
        Assert.Contains("Kopia plików sprzed zmiany", message, StringComparison.Ordinal);
        Assert.NotEqual(before, State());

        var writer = Writer();
        SetSynopsis(writer, "po awarii");
        writer.UndoLast(files.Open());

        Assert.Equal(before, State());
    }

    [Fact]
    public void ConcurrentServer_IsRefused() => Writer().Apply(files.Open(), Request(WriteOperation.SetSynopsis), p =>
    {
        Assert.Contains("Inny proces", Assert.Throws<ScrivenerException>(() => SetSynopsis(Writer(), "x")).Message, StringComparison.Ordinal);
        p.Write(Data(TestProject.Scene1, "synopsis.txt"), Rtf);
    });

    [WindowsOnlyFact]
    public async Task AtomicWrite_WaitsForShortLock()
    {
        var path = Path.Combine(files.Root, "blokada.txt");
        await File.WriteAllTextAsync(path, "stara", TestContext.Current.CancellationToken);
        var blocker = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var write = Task.Run(() => new AtomicFileWriter().Write(path, Rtf), TestContext.Current.CancellationToken);
        await Task.Delay(300, TestContext.Current.CancellationToken);
        Assert.False(write.IsCompleted);
        await blocker.DisposeAsync();
        await write;

        Assert.Equal(Rtf, await File.ReadAllBytesAsync(path, TestContext.Current.CancellationToken));
        Assert.Empty(Directory.GetFiles(files.Root, "*.tmp"));
    }

    /// <summary>Psuje n-ty zapis: wyjątkiem albo po cichu, złą treścią.</summary>
    private sealed class FaultyWriter(int failingWrite, bool corrupt, bool permanent = false) : IFileWriter
    {
        private readonly AtomicFileWriter inner = new();
        private int count;

        public void Write(string path, byte[] content)
        {
            count++;
            if (count == failingWrite && corrupt)
            {
                inner.Write(path, [.. content, 0]);
                return;
            }

            if (count == failingWrite || (permanent && count > failingWrite))
            {
                throw new IOException("Dysk pełny");
            }

            inner.Write(path, content);
        }

        public void Delete(string path)
        {
            if (permanent)
            {
                throw new IOException("Dysk pełny");
            }

            inner.Delete(path);
        }
    }
}
