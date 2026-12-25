using Scrivener.Core.Configuration.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing;

public abstract class PageEditorTestBase : IDisposable
{
    protected TestProject Fixture { get; } = new();
    protected ProjectWriter Writer { get; }

    protected PageEditor Editor { get; }

    protected ScrivenerProject Opened { get; }

    protected PageEditorTestBase()
    {
        var options = new ServerOptions { ProjectRoots = [Fixture.Root], AllowWrites = true, BackupDirectory = Path.Combine(Fixture.Root, "backups") };
        var services = new TestServices(options);
        Writer = services.Get<ProjectWriter>();
        Editor = services.Get<PageEditor>();
        Opened = Fixture.Open();
    }

    public void Dispose()
    {
        Fixture.Dispose();
        GC.SuppressFinalize(this);
    }

    protected string Read(string document) => Opened.ReadContent(Opened.Find(document)).ToMarkdown();

    protected Dictionary<string, string> State() => Directory.EnumerateFileSystemEntries(Fixture.DirectoryPath, "*", SearchOption.AllDirectories)
        .ToDictionary(f => f, f => File.Exists(f) ? Convert.ToBase64String(File.ReadAllBytes(f)) : "directory");
}