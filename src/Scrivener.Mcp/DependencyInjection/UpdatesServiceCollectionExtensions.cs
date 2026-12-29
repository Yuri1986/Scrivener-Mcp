using Microsoft.Extensions.DependencyInjection;

using Scrivener.Core.Configuration.Models;
using Scrivener.Mcp.Updates.Abstractions;
using Scrivener.Mcp.Updates.Models;
using Scrivener.Mcp.Updates.Services;

namespace Scrivener.Mcp.DependencyInjection;

/// <summary>Registrations of the update services. A server registers one of the two sets, by its CheckForUpdates setting.</summary>
internal static class UpdatesServiceCollectionExtensions
{
    /// <summary>The background check, its status and what the install_update tool needs.</summary>
    public static IServiceCollection AddScrivenerUpdates(this IServiceCollection services, StartupServices startup)
    {
        ArgumentNullException.ThrowIfNull(startup);

        services.AddSingleton(startup.Updaters);
        services.AddSingleton(provider =>
        {
            var options = provider.GetRequiredService<ServerOptions>();
            return provider.GetRequiredService<IUpdaterFactory>().Create(new UpdateOptions(options.UpdateChannel, options.GitHubToken));
        });
        services.AddSingleton<UpdateMonitor>();
        services.AddSingleton<IUpdateStatus>(provider => provider.GetRequiredService<UpdateMonitor>());
        services.AddHostedService(provider => provider.GetRequiredService<UpdateMonitor>());
        services.AddSingleton<UpdateNotices>();
        return services;
    }

    /// <summary>A server that does not check for updates: it has nothing to say about them and touches no network.</summary>
    public static IServiceCollection AddScrivenerWithoutUpdates(this IServiceCollection services) =>
        services.AddSingleton<IUpdateStatus, NoUpdateStatus>();
}