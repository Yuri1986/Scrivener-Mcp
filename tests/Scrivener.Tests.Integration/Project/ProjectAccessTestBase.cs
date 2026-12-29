using Scrivener.Core.Project.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project;

public abstract class ProjectAccessTestBase : ProjectTestBase
{
    protected ProjectAccess Access(bool running = false) => new(Fixture.Options, new FakeProcessDetector(running), TestParts.Guard, TestParts.Files, TestParts.FileSystem);
}