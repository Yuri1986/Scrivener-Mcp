using System.Text.Json;

using Microsoft.Extensions.Configuration;

using Scrivener.Core.Configuration.Models;
using Scrivener.Mcp.Updates.Abstractions;

namespace Scrivener.Mcp.Updates.Services;

internal sealed class UpdateSettings : IUpdateSettings
{
    private readonly string _folder;

    /// <param name="folder">The folder with appsettings.json.</param>
    public UpdateSettings(string folder)
    {
        ArgumentNullException.ThrowIfNull(folder);

        _folder = folder;
    }

    public ServerOptions Load(TextWriter output)
    {
        try
        {
            return Bind(new ConfigurationBuilder().SetBasePath(_folder).AddJsonFile("appsettings.json", optional: true));
        }
        catch (Exception e) when (e is InvalidDataException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            output.WriteLine($"Warning: appsettings.json was skipped, because it cannot be loaded. {Describe(e)}");
            output.WriteLine("Its UpdateChannel and GitHubToken are not used now, and the server does not start until the file is corrected.");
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

    /// <summary>Says where the file is wrong, never what stands there, because it may be the GitHubToken.</summary>
    private static string Describe(Exception exception)
    {
        for (var e = exception; e is not null; e = e.InnerException)
        {
            if (e is JsonException { LineNumber: { } line })
            {
                return $"The JSON is invalid near line {line + 1}: check that line and the end of the one before it for a missing comma, "
                    + "a missing quotation mark or a single \\ in a path (it must be \\\\).";
            }
        }

        return exception is IOException or UnauthorizedAccessException
            ? "The file cannot be read: another program may be using it, or access is denied."
            : "Check that it is one JSON object and that no setting is repeated.";
    }
}