using System.Diagnostics;

namespace Scrivener.Core.Project;

public sealed class ScrivenerProcessDetector : IScrivenerProcessDetector
{
    public bool IsRunning()
    {
        var processes = Process.GetProcessesByName("Scrivener");
        foreach (var process in processes)
        {
            process.Dispose();
        }

        return processes.Length > 0;
    }
}