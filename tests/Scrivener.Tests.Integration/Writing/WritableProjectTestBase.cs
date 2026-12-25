using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.IO.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing;

/// <summary>A copy of the test project with writes allowed, and the server's own editors for it.</summary>
public abstract class WritableProjectTestBase : IDisposable
{
    protected WritableProjectTestBase(TimeProvider? clock = null)
    {
        var services = new TestServices(Fixture.WritableOptions(), clock: clock);
        Writer = services.Get<ProjectWriter>();
        Editor = services.Get<ProjectEditor>();
        Pages = services.Get<PageEditor>();
        Opened = Fixture.Open();
    }

    protected TestProject Fixture { get; } = new();

    protected ProjectWriter Writer { get; }

    protected ProjectEditor Editor { get; }

    protected PageEditor Pages { get; }

    protected ScrivenerProject Opened { get; }

    public void Dispose()
    {
        Fixture.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>Every file and directory of the project, to check that nothing changed or that an undo restored every byte.</summary>
    protected Dictionary<string, string> State() => FolderState.Of(Fixture.DirectoryPath);

    protected string ReadMarkdown(string document) => Opened.ReadContent(Opened.Find(document)).ToMarkdown();
}