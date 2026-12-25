using Scrivener.Mcp.Updates.Abstractions;
using Scrivener.Mcp.Updates.Models;

namespace Scrivener.Mcp.Updates.Services;

internal sealed class UpdaterFactory : IUpdaterFactory
{
    private readonly IUpdateInstallerFactory _installers;

    public UpdaterFactory(IUpdateInstallerFactory installers)
    {
        ArgumentNullException.ThrowIfNull(installers);

        _installers = installers;
    }

    public Updater Create(string? token) => new(new GitHubReleases(token, new HttpClient()), _installers.ForCurrentProcess, ReleaseVersion.Running);
}