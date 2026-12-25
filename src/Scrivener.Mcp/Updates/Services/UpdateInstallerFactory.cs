using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Mcp.Updates.Abstractions;
using Scrivener.Mcp.Updates.Models;

namespace Scrivener.Mcp.Updates.Services;

internal sealed class UpdateInstallerFactory : IUpdateInstallerFactory
{
    private readonly IExeVersionReader _versions;
    private readonly IExeRunner _runner;
    private readonly IFileRetry _retry;

    public UpdateInstallerFactory(IExeVersionReader versions, IExeRunner runner, IFileRetry retry)
    {
        ArgumentNullException.ThrowIfNull(versions);
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(retry);

        _versions = versions;
        _runner = runner;
        _retry = retry;
    }

    public UpdateInstaller ForCurrentProcess()
    {
        // There is no ScrivenerMcp.dll next to a released exe. There is one in a development build, whose exe does not work without it.
        return OperatingSystem.IsWindows() && Environment.ProcessPath is { } path && !File.Exists(Path.Combine(AppContext.BaseDirectory, "ScrivenerMcp.dll"))
            ? ForPublishedExe(path)
            : throw new ScrivenerException("Updating works only for a released ScrivenerMcp.exe, on Windows.");
    }

    public UpdateInstaller ForPublishedExe(string path) =>
        new(path, file => ReleaseVersion.TryParse(_versions.Read(file)), _runner.RunVersionAsync, _retry);
}