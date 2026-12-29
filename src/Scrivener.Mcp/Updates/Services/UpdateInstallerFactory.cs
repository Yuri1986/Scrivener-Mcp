using System.IO.Abstractions;

using Scrivener.Core.IO.Abstractions;
using Scrivener.Mcp.Updates.Abstractions;
using Scrivener.Mcp.Updates.Models;

namespace Scrivener.Mcp.Updates.Services;

internal sealed class UpdateInstallerFactory : IUpdateInstallerFactory
{
    private readonly IExeVersionReader _versions;
    private readonly IExeRunner _runner;
    private readonly IFileRetry _retry;
    private readonly IFileSystem _fileSystem;
    private readonly ISystemEnvironment _environment;

    public UpdateInstallerFactory(IExeVersionReader versions, IExeRunner runner, IFileRetry retry, IFileSystem fileSystem, ISystemEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(versions);
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(retry);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(environment);

        _versions = versions;
        _runner = runner;
        _retry = retry;
        _fileSystem = fileSystem;
        _environment = environment;
    }

    public IUpdateInstaller? ForCurrentProcess()
    {
        // There is no ScrivenerMcp.dll next to a released exe. There is one in a development build, whose exe does not work without it.
        return _environment.IsWindows && _environment.ProcessPath is { } path && !_fileSystem.File.Exists(Path.Combine(_environment.BaseDirectory, "ScrivenerMcp.dll"))
            ? ForPublishedExe(path)
            : null;
    }

    public IUpdateInstaller ForPublishedExe(string path) =>
        new UpdateInstaller(path, file => ReleaseVersion.TryParse(_versions.Read(file)), _runner.RunVersionAsync, _retry, _fileSystem);
}