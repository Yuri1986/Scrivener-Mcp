using System.Diagnostics;

using Scrivener.Core.Project.Abstractions;

namespace Scrivener.Core.Project.Services;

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