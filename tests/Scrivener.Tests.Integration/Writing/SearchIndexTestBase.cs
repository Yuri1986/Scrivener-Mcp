using System.Xml.Linq;

using Scrivener.Core.Configuration.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing;

public abstract class SearchIndexTestBase : IDisposable
{
    protected TestProject Fixture { get; } = new();
    protected ProjectWriter Writer { get; }

    protected ProjectEditor Editor { get; }

    protected PageEditor Pages { get; }

    protected ScrivenerProject Opened { get; }

    protected SearchIndexTestBase()
    {
        var options = new ServerOptions { ProjectRoots = [Fixture.Root], AllowWrites = true, BackupDirectory = Path.Combine(Fixture.Root, "backups") };
        var services = new TestServices(options);
        Writer = services.Get<ProjectWriter>();
        Editor = services.Get<ProjectEditor>();
        Pages = services.Get<PageEditor>();
        Opened = Fixture.Open();
    }

    protected string IndexPath => Path.Combine(Fixture.DirectoryPath, "Files", "search.indexes");

    public void Dispose()
    {
        Fixture.Dispose();
        GC.SuppressFinalize(this);
    }

    protected XElement? Entry(string id) => XDocument.Load(IndexPath).Descendants("Document").SingleOrDefault(d => (string?)d.Attribute("ID") == id);
}