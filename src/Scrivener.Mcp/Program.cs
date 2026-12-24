using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using Scrivener.Core.Configuration;
using Scrivener.Core.IO;
using Scrivener.Core.Project;
using Scrivener.Core.Text;
using Scrivener.Core.Writing;
using Scrivener.Mcp.Hosting;
using Scrivener.Mcp.Tools;
using Scrivener.Mcp.Updates;
using Scrivener.Wiki;

EncodingSetup.EnsureRegistered();

// Aktualizacja z terminala działa bez MCP i niezależnie od ustawień.
if (UpdateCommand.Recognizes(args))
{
    return await UpdateCommand.RunAsync(args).ConfigureAwait(false);
}

// Exe może zostać podmieniony w trakcie pracy, także z terminala.
UpdateInstaller.PreloadAssemblies();

// Content root = katalog exe, bo Claude Desktop uruchamia serwer z nieokreślonym katalogiem roboczym.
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

// stdout należy wyłącznie do protokołu MCP. Logi na stderr i do pliku.
builder.Logging.ClearProviders();
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Logging.AddProvider(new FileLoggerProvider(FileLoggerProvider.DefaultDirectory));
builder.Logging.SetMinimumLevel(LogLevel.Information);

builder.Services.AddOptions<ServerOptions>().Bind(builder.Configuration)
    .Validate(o => o.MaxResultChars >= 200, "MaxResultChars musi wynosić co najmniej 200.")
    .ValidateOnStart();
builder.Services.AddSingleton<IScrivenerProcessDetector, ScrivenerProcessDetector>();
builder.Services.AddSingleton(sp => new ProjectAccess(
    sp.GetRequiredService<IOptions<ServerOptions>>().Value, sp.GetRequiredService<IScrivenerProcessDetector>()));
builder.Services.AddSingleton<ProjectSession>();
builder.Services.AddSingleton<WikiSession>();
builder.Services.AddSingleton<WikiReminder>();
builder.Services.AddSingleton<IFileWriter, AtomicFileWriter>();
builder.Services.AddSingleton(sp => new WritePolicy(
    sp.GetRequiredService<IOptions<ServerOptions>>().Value, sp.GetRequiredService<ProjectAccess>()));
builder.Services.AddSingleton(sp => new ProjectWriter(
    sp.GetRequiredService<IOptions<ServerOptions>>().Value, sp.GetRequiredService<WritePolicy>(), sp.GetRequiredService<IFileWriter>()));
builder.Services.AddSingleton(sp => new ProjectEditor(
    sp.GetRequiredService<ProjectWriter>(), sp.GetRequiredService<IOptions<ServerOptions>>().Value, TimeProvider.System));

builder.Services.AddSingleton(sp => new WikiExchange(sp.GetRequiredService<ProjectEditor>(), TimeProvider.System));
builder.Services.AddSingleton(sp => new WikiSync(sp.GetRequiredService<ProjectEditor>(), TimeProvider.System));

// Wyniki narzędzi bez escapowania polskich znaków (\u0105 itd.), żeby Claude widział czysty tekst.
var toolJsonOptions = new JsonSerializerOptions(McpJsonUtilities.DefaultOptions)
{
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
};

var mcp = builder.Services
    .AddMcpServer(o => o.ServerInstructions =
        "Wiki i projekt nie synchronizują się same. Po każdej zmianie powiązanego dokumentu lub artykułu, także zrobionej innym narzędziem, " +
        "powiedz autorowi, że druga strona ma starą wersję, i zaproponuj przeniesienie zmiany: pull_from_wiki z wiki do projektu, push_to_wiki w odwrotną stronę. " +
        "Gdy wynik narzędzia ma pole reminder, przekaż je autorowi.")
    .WithStdioServerTransport()
    .WithToolsFromAssembly(serializerOptions: toolJsonOptions);

if (builder.Configuration.GetValue<bool>(nameof(ServerOptions.CheckForUpdates)))
{
    builder.Services.AddSingleton(sp => new Updater(
        new GitHubReleases(sp.GetRequiredService<IOptions<ServerOptions>>().Value.GitHubToken), UpdateInstaller.ForCurrentProcess, ReleaseVersion.Running));
    builder.Services.AddSingleton<UpdateMonitor>();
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

await builder.Build().RunAsync().ConfigureAwait(false);
return 0;
