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

    // The one place that creates an HttpClient: the updater is the server's only network user (CLAUDE.md, rule 6;
    // docs/decisions/0014-guardrail-checks.md).
    public IUpdater Create(UpdateOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

#pragma warning disable RS0030
        var releases = new GitHubReleases(options.Token, new HttpClient());
#pragma warning restore RS0030
        return new Updater(releases, _installers.ForCurrentProcess, ReleaseVersion.Running, new Lazy<UpdateChannel>(() => UpdateChannel.Parse(options.Channel)));
    }
}