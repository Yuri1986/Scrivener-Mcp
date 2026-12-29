using System.IO.Abstractions;

using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.IO.Services;
using Scrivener.Mcp.Updates.Abstractions;
using Scrivener.Mcp.Updates.Services;

namespace Scrivener.Mcp.DependencyInjection;

/// <summary>
/// The services that exist before the container, because the terminal commands run without it. The container registers these same objects,
/// so the server has one of each.
/// </summary>
internal sealed class StartupServices
{
    public StartupServices()
    {
        FileSystem = new FileSystem();
        Environment = new SystemEnvironment();
        FileReader = new SharedFileReader();
        Pause = new ThreadPause();
        Retry = new FileRetry(Pause);
        Preloader = new AssemblyPreloader();
        Updaters = new UpdaterFactory(new UpdateInstallerFactory(new ExeVersionReader(FileReader), new ExeRunner(), Retry, FileSystem, Environment));
    }

    public IFileSystem FileSystem { get; }

    public ISystemEnvironment Environment { get; }

    public ISharedFileReader FileReader { get; }

    public IPause Pause { get; }

    public IFileRetry Retry { get; }

    public IAssemblyPreloader Preloader { get; }

    public IUpdaterFactory Updaters { get; }
}