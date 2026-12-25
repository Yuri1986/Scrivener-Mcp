using Microsoft.Extensions.Configuration;

using Scrivener.Core.Configuration.Models;
using Scrivener.Mcp.Updates.Abstractions;

namespace Scrivener.Mcp.Updates.Services;

internal sealed class UpdateSettings : IUpdateSettings
{
    public ServerOptions Load(TextWriter output)
    {
        try
        {
            return Bind(new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory).AddJsonFile("appsettings.json", optional: true));
        }
        catch (Exception e) when (e is InvalidDataException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            output.WriteLine("Warning: appsettings.json was skipped, because it cannot be loaded.");
            return Bind(new ConfigurationBuilder());
        }

        // Only these two settings: an invalid value of another one does not matter here.
        static ServerOptions Bind(IConfigurationBuilder builder)
        {
            var configuration = builder.AddEnvironmentVariables(prefix: "SCRIVENERMCP_").Build();
            return new ServerOptions
            {
                UpdateChannel = configuration[nameof(ServerOptions.UpdateChannel)] ?? "stable",
                GitHubToken = configuration[nameof(ServerOptions.GitHubToken)],
            };
        }
    }
}