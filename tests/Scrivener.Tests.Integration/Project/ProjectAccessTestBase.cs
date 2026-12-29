using Scrivener.Core.Project.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project;

public abstract class ProjectAccessTestBase : ProjectTestBase
{
    protected ProjectAccess Access() => new(Fixture.Options, TestParts.Guard, TestParts.FileSystem);

    protected static ProjectState State(bool running = false) => new(new FakeProcessDetector(running), TestParts.Guard, TestParts.Files, TestParts.FileSystem);
}