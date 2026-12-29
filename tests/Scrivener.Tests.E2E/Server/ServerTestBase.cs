using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;

using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.E2E.Server;

/// <summary>
/// Starts the real server process and talks to it over stdio, like Claude Desktop.
/// The variable SCRIVENER_E2E_EXE points to a published exe: the package workflow uses it to test the file that goes into the release.
/// </summary>
public abstract class ServerTestBase : IAsyncDisposable
{
    protected static readonly string[] WritingTools =
    [
        "add_keywords", "append_note", "create_page", "edit_manuscript", "export_to_wiki", "import_from_wiki", "pull_from_wiki", "push_to_wiki", "remove_keywords", "resolve_differences", "set_custom_metadata", "set_label", "set_status", "set_synopsis",
        "undo_last_change", "unlink", "update_page",
    ];

    protected static readonly string[] NewKeywords = ["fresh trope ż"];

    protected static readonly string[] AdditiveTools = ["add_keywords", "append_note", "create_page", "export_to_wiki", "import_from_wiki"];

    protected static readonly string[] ReadingTools =
    [
        "compare_snapshot", "export_outline", "find_mentions", "find_projects", "get_binder", "get_metadata", "link_status", "list_metadata_definitions",
        "list_snapshots", "open_project", "project_overview", "query_by_metadata", "read_document", "read_folder", "read_snapshot", "search",
        "server_status", "verify_integrity", "wiki_list", "wiki_read", "wiki_search",
        "word_counts",
    ];

    protected static readonly string? PublishedExe = Environment.GetEnvironmentVariable("SCRIVENER_E2E_EXE") is { Length: > 0 } path ? path : null;

    private readonly ConcurrentQueue<string> _serverLog = new();

    protected TestProject Fixture { get; } = new();

    /// <summary>What the server has written to stderr so far, line by line. The file log gets the same entries.</summary>
    protected IReadOnlyCollection<string> ServerLog => _serverLog;

    protected McpClient Client { get; private set; } = null!;

    [Before(Test)]
    public async Task StartServer() => Client = await Connect(checkForUpdates: false, PublishedExe);

    protected Task<McpClient> Connect(bool checkForUpdates, string? exe, bool allowManuscriptEdits = false) => McpClient.CreateAsync(
        new StdioClientTransport(new StdioClientTransportOptions
        {
            Name = "scrivener",
            Command = exe ?? "dotnet",
            Arguments = PublishedExe is null ? [Path.Combine(AppContext.BaseDirectory, "ScrivenerMcp.dll")] : [],
            StandardErrorLines = _serverLog.Enqueue,
            EnvironmentVariables = new Dictionary<string, string?>
            {
                ["SCRIVENERMCP_ProjectRoots__0"] = Fixture.Root,
                ["SCRIVENERMCP_AllowWrites"] = "true",
                // Without permission the variable is absent, as in the settings of someone who has never heard of it.
                ["SCRIVENERMCP_AllowManuscriptEdits"] = allowManuscriptEdits ? "true" : null,
                ["SCRIVENERMCP_BackupDirectory"] = Path.Combine(Fixture.Root, "backups"),
                ["SCRIVENERMCP_WikiRoot"] = Path.Combine(TestProject.FixturesDirectory, "wiki", "wikilinks"),
                ["SCRIVENERMCP_WikiDialect"] = "wikilinks",
                ["SCRIVENERMCP_CheckForUpdates"] = checkForUpdates ? "true" : "false",
                // Invalid update settings must not stop the server or its tools. The server will not check such a channel over the network.
                ["SCRIVENERMCP_UpdateChannel"] = "unknown",
                ["SCRIVENERMCP_GitHubToken"] = "secret token ż",
            },
        }),
        cancellationToken: TestContext.Current!.Execution.CancellationToken);

    public async ValueTask DisposeAsync()
    {
        await Client.DisposeAsync();
        Fixture.Dispose();
        GC.SuppressFinalize(this);
    }

    protected async Task<(string Text, bool IsError)> Call(string tool, Dictionary<string, object?>? arguments = null)
    {
        var result = await Client.CallToolAsync(tool, arguments, cancellationToken: TestContext.Current!.Execution.CancellationToken);
        return (string.Concat(result.Content.OfType<TextContentBlock>().Select(c => c.Text)), result.IsError == true);
    }

    /// <summary>The first line of the server's log with this text. The log arrives on its own stream, so it may come after the tool's result.</summary>
    protected async Task<string> LogLine(string fragment)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current!.Execution.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(30));
        while (true)
        {
            if (_serverLog.FirstOrDefault(l => l.Contains(fragment, StringComparison.Ordinal)) is { } line)
            {
                return line;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(50), limit.Token);
        }
    }

    protected static async Task<(string Output, int ExitCode)> RunCommand(string? exe, string argument)
    {
        using var process = Process.Start(new ProcessStartInfo(exe ?? "dotnet",
            exe is null ? [Path.Combine(AppContext.BaseDirectory, "ScrivenerMcp.dll"), argument] : [argument])
        {
            RedirectStandardOutput = true,
            StandardOutputEncoding = Encoding.UTF8,
            CreateNoWindow = true,
        })!;
        var output = await process.StandardOutput.ReadToEndAsync(TestContext.Current!.Execution.CancellationToken);
        await process.WaitForExitAsync(TestContext.Current!.Execution.CancellationToken);
        return (output, process.ExitCode);
    }
}