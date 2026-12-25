using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project;

/// <summary>Tests on a real project from Scrivener 3.1.6 for Windows.</summary>
public abstract class ProjectTestBase : IDisposable
{
    protected TestProject Fixture { get; } = new();

    public void Dispose()
    {
        Fixture.Dispose();
        GC.SuppressFinalize(this);
    }
}