using System.Text;
using System.Xml.Linq;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.Writing.Models;
using Scrivener.Core.Writing.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.IO.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing;

public abstract class ProjectWriterTestBase : IDisposable
{
    protected const string Page = "11111111-2222-4333-8444-555555555555";
    protected const string Inbox = "99999999-2222-4333-8444-555555555555";
    protected const string Scrivx = "Przykład Testowy.scrivx";
    protected const string Checksum = "Files/Data/docs.checksum";

    protected static readonly byte[] Rtf = Encoding.ASCII.GetBytes(@"{\rtf1\ansi new}");

    protected TestProject Fixture { get; } = new();

    public static IEnumerable<WriteOperation> AllOperations() => Enum.GetValues<WriteOperation>();

    protected string Backups => Path.Combine(Fixture.Root, "backups ż");

    public void Dispose()
    {
        Fixture.Dispose();
        GC.SuppressFinalize(this);
    }

    protected ProjectWriter Writer(IFileWriter? io = null, bool allowWrites = true, bool running = false, string? backups = null, IDurableFiles? records = null)
    {
        var options = new ServerOptions { ProjectRoots = [Fixture.Root], AllowWrites = allowWrites, BackupDirectory = backups ?? Backups };
        return new TestServices(options, io, new FakeProcessDetector(running), records: records).Get<ProjectWriter>();
    }

    protected IReadOnlyList<ChangeEntry> History() => Changes().History(Fixture.Open());

    protected ChangeHistory Changes() =>
        new TestServices(new ServerOptions { ProjectRoots = [Fixture.Root], AllowWrites = true, BackupDirectory = Backups }).Get<ChangeHistory>();

    /// <summary>The backup folders of single changes; none before the first write.</summary>
    protected string[] ChangeFolders() => !Directory.Exists(Backups) ? [] : [.. Directory.GetDirectories(Backups).SelectMany(Directory.GetDirectories)];

    protected static ChangeRequest Request(WriteOperation operation, string id = TestProject.Scene1) =>
        new("test", operation, id, "document", "field", "before", "after ąę");

    protected static string Data(string id, string file) => $"Files/Data/{id}/{file}";

    protected ChangeEntry? SetSynopsis(ProjectWriter writer, string text) => writer.Apply(
        Fixture.Open(), Request(WriteOperation.SetSynopsis),
        p => p.Write(Data(TestProject.Scene1, "synopsis.txt"), Encoding.UTF8.GetBytes(text)));

    protected ChangeEntry? CreatePage(ProjectWriter writer) => writer.Apply(Fixture.Open(), Request(WriteOperation.CreatePage, Page), p =>
    {
        EditBinder(p, x => x.Root!.Element("Binder")!.Add(Item(Inbox, "Folder", "Claude Folder", Item(Page, "Text", "New page ż"))));
        p.Write(Data(Page, "content.rtf"), Rtf);
    });

    protected static XElement Item(string id, string type, string title, params XElement[] children) => new(
        "BinderItem", new XAttribute("UUID", id), new XAttribute("Type", type), new XElement("Title", title), new XElement("Children", children));

    protected static XElement Find(XDocument xml, string id) => xml.Descendants("BinderItem").Single(i => (string?)i.Attribute("UUID") == id);

    protected static void EditBinder(ChangePlan plan, Action<XDocument> edit)
    {
        using var input = new MemoryStream(plan.Read(Scrivx)!);
        var xml = XDocument.Load(input);
        edit(xml);
        using var output = new MemoryStream();
        xml.Save(output);
        plan.Write(Scrivx, output.ToArray());
    }

    protected Dictionary<string, string> State() => FolderState.Of(Fixture.DirectoryPath);

    protected async Task AssertDenied(string expected, Action action)
    {
        var before = State();
        var message = Assert.Throws<ScrivenerException>(action).Message;
        await Assert.That(message).StartsWith("Write refused");
        await Assert.That(message).Contains(expected);
        await Assert.That(State()).IsEquivalentTo(before);
    }
}