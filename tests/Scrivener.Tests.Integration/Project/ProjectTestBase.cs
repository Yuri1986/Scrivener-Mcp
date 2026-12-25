using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project;

/// <summary>A copy of the project created in Scrivener 3.1.6 for Windows, in a temp folder that is deleted after each test.</summary>
public abstract class ProjectTestBase : IDisposable
{
    protected TestProject Fixture { get; } = new();

    public void Dispose()
    {
        Fixture.Dispose();
        GC.SuppressFinalize(this);
    }

    protected string SnapshotFolder(string id) => Path.Combine(Fixture.DirectoryPath, "Snapshots", id + ".snapshots");
}