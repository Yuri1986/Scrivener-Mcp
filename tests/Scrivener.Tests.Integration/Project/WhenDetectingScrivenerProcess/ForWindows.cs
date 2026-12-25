using System.Diagnostics;

using Scrivener.Core.Project.Services;
using Scrivener.Tests.Common.Platform.Services;

namespace Scrivener.Tests.Integration.Project.WhenDetectingScrivenerProcess;

public sealed class ForWindows
{
    /// <summary>Scrivener may be running on the author's computer, so the answer is compared with the process list, not with a fixed value.</summary>
    [WindowsOnlyFact]
    public void AgreesWithTheProcessList()
    {
        var processes = Process.GetProcessesByName("Scrivener");
        var expected = processes.Length > 0;
        Array.ForEach(processes, p => p.Dispose());

        Assert.Equal(expected, new ScrivenerProcessDetector().IsRunning());
    }
}