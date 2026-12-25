using Scrivener.Core.Project.Services;
using Scrivener.Tests.Common.Platform.Services;

namespace Scrivener.Tests.Integration.Project.WhenDetectingScrivenerProcess;

public sealed class ForWindows : ProjectAccessTestBase
{
    [WindowsOnlyFact]
    public void AgreesWithTheProcessList() => Assert.False(new ScrivenerProcessDetector().IsRunning());
}