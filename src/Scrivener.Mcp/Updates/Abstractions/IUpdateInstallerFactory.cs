using Scrivener.Mcp.Updates.Services;

namespace Scrivener.Mcp.Updates.Abstractions;

internal interface IUpdateInstallerFactory
{
    /// <summary>The installer for the running server. Refuses when it is not a released exe on Windows.</summary>
    UpdateInstaller ForCurrentProcess();

    UpdateInstaller ForPublishedExe(string path);
}