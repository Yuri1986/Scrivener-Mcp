using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project;

public abstract class SnapshotTestBase : IDisposable
{
    protected TestProject Fixture { get; } = new();

    public void Dispose()
    {
        Fixture.Dispose();
        GC.SuppressFinalize(this);
    }

    protected string Folder(string id) => Path.Combine(Fixture.DirectoryPath, "Snapshots", id + ".snapshots");
}