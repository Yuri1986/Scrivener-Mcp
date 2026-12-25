using Scrivener.Core.Project.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project;

public abstract class ProjectAccessTestBase : IDisposable
{
    protected TestProject Fixture { get; } = new();

    public void Dispose()
    {
        Fixture.Dispose();
        GC.SuppressFinalize(this);
    }

    protected ProjectAccess Access(bool running = false) => new(Fixture.Options, new FakeProcessDetector(running), TestParts.Guard);
}