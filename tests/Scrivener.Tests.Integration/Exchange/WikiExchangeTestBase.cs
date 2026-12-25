using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;
using Scrivener.Wiki.Exchange.Services;
using Scrivener.Wiki.Storage.Abstractions;
using Scrivener.Wiki.Synchronization.Models;
using Scrivener.Wiki.Synchronization.Services;

namespace Scrivener.Tests.Integration.Exchange;

public abstract class WikiExchangeTestBase : IDisposable
{
    protected const string Ala = "Postacie/Ala.md";

    protected TestProject Fixture { get; } = new();
    protected string Root { get; }

    protected TestServices Services { get; }

    protected ProjectWriter Writer { get; }

    protected WikiExchange Exchange { get; }

    protected ScrivenerProject Opened { get; }

    protected IWikiStore Store { get; }

    protected WikiExchangeTestBase()
    {
        Root = Path.Combine(Fixture.Root, "Wiki ż");
        var source = Path.Combine(TestProject.FixturesDirectory, "wiki", "markdown");
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(Root, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }

        // Git does not store the empty directories of documents, and the integrity check reports them.
        Opened = Fixture.Open();
        foreach (var item in Opened.ItemsWithTrash().Where(i => i.Parent is not null))
        {
            Directory.CreateDirectory(Fixture.DataFile(item.Id, ""));
        }

        Services = new TestServices(Options);
        Writer = Services.Get<ProjectWriter>();
        Exchange = Services.Get<WikiExchange>();
        Store = TestParts.Wiki(Root);
    }

    protected ServerOptions Options => new()
    {
        ProjectRoots = [Fixture.Root],
        AllowWrites = true,
        BackupDirectory = Path.Combine(Fixture.Root, "backups"),
        WikiRoot = Root,
    };

    public void Dispose()
    {
        Fixture.Dispose();
        GC.SuppressFinalize(this);
    }

    protected string Article(string path) => Path.Combine([Root, .. path.Split('/')]);

    protected Dictionary<string, string> State() => new[] { Fixture.DirectoryPath, Root }
        .SelectMany(d => Directory.EnumerateFiles(d, "*", SearchOption.AllDirectories))
        .ToDictionary(f => f, f => Convert.ToBase64String(File.ReadAllBytes(f)));

    protected WikiSync Sync => Services.Get<WikiSync>();

    protected ProjectEditor Editor => Services.Get<ProjectEditor>();

    protected string Imported()
    {
        var id = Exchange.Import(Opened, Store, Ala, null).Id;
        Assert.Equal(LinkState.Synced, State(id));
        return id;
    }

    protected LinkState State(string id) => Assert.Single(Sync.Status(Opened, Store, id, null)).State;

    /// <summary>An edit by the author in Scrivener, bypassing the server.</summary>
    protected void EditDocument(string id, string old, string changed)
    {
        var path = Fixture.DataFile(id, "content.rtf");
        var rtf = File.ReadAllText(path, Encoding.Latin1);
        Assert.Contains(old, rtf, StringComparison.Ordinal);
        File.WriteAllText(path, rtf.Replace(old, changed, StringComparison.Ordinal), Encoding.Latin1);
    }

    protected void EditArticle(string old, string changed)
    {
        var text = File.ReadAllText(Article(Ala));
        Assert.Contains(old, text, StringComparison.Ordinal);
        File.WriteAllText(Article(Ala), text.Replace(old, changed, StringComparison.Ordinal));
    }

    protected static void Refused(string expected, Action action) =>
        Assert.Contains(expected, Assert.Throws<ScrivenerException>(action).Message, StringComparison.Ordinal);
}