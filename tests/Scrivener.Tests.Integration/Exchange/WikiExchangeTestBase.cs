using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.IO.Services;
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

        Fixture.CreateEmptyDataFolders();
        Opened = Fixture.Open();

        Services = new TestServices(Options);
        Writer = Services.Get<ProjectWriter>();
        Exchange = Services.Get<WikiExchange>();
        Store = TestParts.Wiki(Root);
    }

    protected ServerOptions Options => Fixture.WritableOptions(Root);

    public void Dispose()
    {
        Fixture.Dispose();
        GC.SuppressFinalize(this);
    }

    protected string Article(string path) => Path.Combine([Root, .. path.Split('/')]);

    protected Dictionary<string, string> State() => FolderState.OfFiles(Fixture.DirectoryPath, Root);

    protected WikiSync Sync => Services.Get<WikiSync>();

    protected WikiLinks Links => Services.Get<WikiLinks>();

    protected ProjectEditor Editor => Services.Get<ProjectEditor>();

    protected async Task<string> Imported()
    {
        var id = Exchange.Import(Opened, Store, Ala, null).Id;
        await Assert.That(State(id)).IsEqualTo(LinkState.Synced);
        return id;
    }

    protected LinkState State(string id) => Links.Status(Opened, Store, id, null).Single().State;

    /// <summary>An edit by the author in Scrivener, bypassing the server.</summary>
    protected async Task EditDocument(string id, string old, string changed)
    {
        var path = Fixture.DataFile(id, "content.rtf");
        var rtf = File.ReadAllText(path, Encoding.Latin1);
        await Assert.That(rtf).Contains(old);
        File.WriteAllText(path, rtf.Replace(old, changed, StringComparison.Ordinal), Encoding.Latin1);
    }

    protected async Task EditArticle(string old, string changed)
    {
        var text = File.ReadAllText(Article(Ala));
        await Assert.That(text).Contains(old);
        File.WriteAllText(Article(Ala), text.Replace(old, changed, StringComparison.Ordinal));
    }

    protected static async Task Refused(string expected, Action action) =>
        await Assert.That(Assert.Throws<ScrivenerException>(action).Message).Contains(expected);
}