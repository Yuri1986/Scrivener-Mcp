namespace Scrivener.Mcp.Updates.Abstractions;

internal interface IUpdateInstallerFactory
{
    /// <summary>The installer for the running server; <c>null</c> when it cannot be updated, because it is not a released exe on Windows.</summary>
    IUpdateInstaller? ForCurrentProcess();

    IUpdateInstaller ForPublishedExe(string path);
}