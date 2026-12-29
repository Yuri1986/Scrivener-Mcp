using System.IO.Abstractions;
using System.Text.Encodings.Web;
using System.Text.Json;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using ModelContextProtocol;
using ModelContextProtocol.Protocol;

using Scrivener.Core.Configuration.Models;
using Scrivener.Core.IO.Services;
using Scrivener.Mcp.DependencyInjection;
using Scrivener.Mcp.Hosting.Services;
using Scrivener.Mcp.Tools.Services;
using Scrivener.Mcp.Updates.Abstractions;
using Scrivener.Mcp.Updates.Services;


// Updating from a terminal works without MCP and regardless of the settings.
var preloader = new AssemblyPreloader();
var fileSystem = new FileSystem();
var updaters = new UpdaterFactory(new UpdateInstallerFactory(new ExeVersionReader(new SharedFileReader()), new ExeRunner(), new FileRetry(new ThreadPause()), fileSystem));
var command = new UpdateCommand(args, new UpdateSettings(AppContext.BaseDirectory), updaters, preloader);
if (command.IsRequested)
{
    return await command.RunInConsoleAsync().ConfigureAwait(false);
}

// The exe may be replaced while running, also from a terminal.
preloader.Preload();

// Content root = the exe directory, because Claude Desktop starts the server in an unspecified working directory.
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
    DisableDefaults = true,
});

builder.Configuration
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
    .AddEnvironmentVariables(prefix: "SCRIVENERMCP_")
    .AddCommandLine(args);

// stdout belongs to the MCP protocol alone. Logs go to stderr and to a file.
builder.Logging.ClearProviders();
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Logging.AddProvider(new FileLoggerProvider(FileLoggerProvider.DefaultDirectory, TimeProvider.System, fileSystem));
builder.Logging.SetMinimumLevel(LogLevel.Information);

builder.Services.AddOptions<ServerOptions>().Bind(builder.Configuration)
    .Validate(o => o.MaxResultChars >= 200, "MaxResultChars must be at least 200.")
    .ValidateOnStart();
builder.Services.AddScrivenerServices();

// Tool results do not escape Polish characters (\u0105 etc.), so that Claude sees plain text.
var toolJsonOptions = new JsonSerializerOptions(McpJsonUtilities.DefaultOptions)
{
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
};

var mcp = builder.Services
    .AddMcpServer(o => o.ServerInstructions =
        "The wiki and the project do not sync by themselves. After every change to a linked document or article, also one made with another tool, " +
        "tell the author that the other side has the old version and suggest transferring the change: pull_from_wiki from the wiki to the project, push_to_wiki the other way. " +
        "When both sides have changed, neither is right by default: list the differences with resolve_differences and ask the author which side to keep for each one. " +
        "When a tool result has a reminder field, pass it on to the author.")
    .WithStdioServerTransport()
    .WithToolsFromAssembly(serializerOptions: toolJsonOptions)
    // A refusal becomes the tool's result here, before the SDK would log it together with its text.
    .WithRequestFilters(filters => filters.AddCallToolFilter(next => (context, cancellationToken) =>
        context.Services!.GetRequiredService<ToolRefusals>().RunAsync(context, next, cancellationToken)));

if (builder.Configuration.GetValue<bool>(nameof(ServerOptions.CheckForUpdates)))
{
    builder.Services.AddSingleton<IUpdaterFactory>(updaters);
    builder.Services.AddSingleton(sp => sp.GetRequiredService<IUpdaterFactory>().Create(sp.GetRequiredService<ServerOptions>().GitHubToken));
    builder.Services.AddSingleton<UpdateMonitor>();
    builder.Services.AddSingleton<IUpdateStatus>(sp => sp.GetRequiredService<UpdateMonitor>());
    builder.Services.AddHostedService(sp => sp.GetRequiredService<UpdateMonitor>());
    mcp.WithTools<UpdateTools>(toolJsonOptions)
        .WithRequestFilters(filters => filters.AddCallToolFilter(next => async (context, cancellationToken) =>
        {
            var result = await next(context, cancellationToken).ConfigureAwait(false);
            if (context.Services?.GetService<UpdateMonitor>()?.TakeNotice() is { } notice)
            {
                result.Content.Add(new TextContentBlock { Text = notice });
            }

            return result;
        }));
}
else
{
    builder.Services.AddSingleton<IUpdateStatus, NoUpdateStatus>();
}

await builder.Build().RunAsync().ConfigureAwait(false);
return 0;