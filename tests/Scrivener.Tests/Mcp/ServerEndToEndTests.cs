using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Scrivener.Mcp.Hosting;
using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Mcp;

/// <summary>Uruchamia prawdziwy proces serwera i rozmawia z nim po stdio, tak jak Claude Desktop.</summary>
public sealed class ServerEndToEndTests : IAsyncLifetime
{
    private static readonly string[] ExpectedTools =
    [
        "export_outline", "find_mentions", "find_projects", "get_binder", "get_metadata", "list_metadata_definitions", "open_project",
        "project_overview", "query_by_metadata", "read_document", "read_folder", "search", "server_status", "undo_last_change", "word_counts",
    ];

    private readonly TestProject files = new();
    private McpClient client = null!;

    public async ValueTask InitializeAsync() => client = await McpClient.CreateAsync(
        new StdioClientTransport(new StdioClientTransportOptions
        {
            Name = "scrivener",
            Command = "dotnet",
            Arguments = [Path.Combine(AppContext.BaseDirectory, "ScrivenerMcp.dll")],
            EnvironmentVariables = new Dictionary<string, string?> { ["SCRIVENERMCP_ProjectRoots__0"] = files.Root },
        }),
        cancellationToken: TestContext.Current.CancellationToken);

    public async ValueTask DisposeAsync()
    {
        await client.DisposeAsync();
        files.Dispose();
    }

    private async Task<(string Text, bool IsError)> Call(string tool, Dictionary<string, object?>? arguments = null)
    {
        var result = await client.CallToolAsync(tool, arguments, cancellationToken: TestContext.Current.CancellationToken);
        return (string.Concat(result.Content.OfType<TextContentBlock>().Select(c => c.Text)), result.IsError == true);
    }

    [Fact]
    public async Task Tools_AreMarkedReadOnlyOrDestructive()
    {
        var tools = await client.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(ExpectedTools, tools.Select(t => t.Name).Order(StringComparer.Ordinal));
        Assert.All(tools, t =>
        {
            Assert.Equal(t.Name != "undo_last_change", t.ProtocolTool.Annotations?.ReadOnlyHint);
            Assert.Equal(t.Name == "undo_last_change", t.ProtocolTool.Annotations?.DestructiveHint);
            Assert.False(t.ProtocolTool.Annotations?.OpenWorldHint);
        });
    }

    [Theory]
    [InlineData("project_overview", null, null, "Synopsa: Ala wypływa z przystani")]
    [InlineData("get_binder", null, null, "Do usunięcia [Text]")]
    [InlineData("read_document", "document", "Scena 1: Żółta łódź", "**łodzią**")]
    [InlineData("read_folder", "folder", "Rozdział 2 - Środek", "Wspomnienie z dzieciństwa")]
    [InlineData("search", "query", "PRZYPIS ĄĘ", "Akapitów z „PRZYPIS ĄĘ”: 1")]
    [InlineData("search", "query", "macierzanka", "— notatki")]
    [InlineData("find_mentions", "term", "Borys", "konfliktu z Borysem")]
    [InlineData("get_metadata", "document", "Scena 1: Żółta łódź", "żeglarstwo")]
    [InlineData("list_metadata_definitions", null, null, "zmierzch")]
    [InlineData("query_by_metadata", "keyword", "łódź ćma", "Scena 3a: Wspomnienie")]
    [InlineData("export_outline", "format", "csv", "Scena 3a: Wspomnienie\",\"Text\",\"12\"")]
    [InlineData("export_outline", "format", "markdown", "| --- |")]
    [InlineData("word_counts", null, null, "Razem: 119 słów (z włączoną kompilacją: 107)")]
    public async Task ReadTools_ReturnFixtureContent(string tool, string? name, string? value, string expected)
    {
        var (text, isError) = await Call(tool, name is null ? null : new() { [name] = value });

        Assert.False(isError, text);
        Assert.Contains(expected, text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OpenProject_ReportsStateAndRefusesOutsideRoots()
    {
        var (text, isError) = await Call("open_project", new() { ["path"] = files.DirectoryPath });
        Assert.False(isError, text);
        Assert.Contains("Przykład Testowy", text, StringComparison.Ordinal);

        (text, isError) = await Call("open_project", new() { ["path"] = Path.GetTempPath() });
        Assert.True(isError);
        Assert.Contains("poza ProjectRoots", text, StringComparison.Ordinal);

        (text, isError) = await Call("undo_last_change");
        Assert.True(isError);
        Assert.Contains("AllowWrites", text, StringComparison.Ordinal);

        (text, isError) = await Call("server_status");
        Assert.False(isError, text);

        (text, isError) = await Call("query_by_metadata", new() { ["label"] = "POV: Nikt" });
        Assert.True(isError);
        Assert.Contains("POV: Borys", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Paging_ReturnsWholeTextInParts()
    {
        var source = string.Concat(Enumerable.Range(0, 100).Select(i => $"wiersz {i} 🙂🙂🙂\n"));
        var pages = new List<string>();
        for (var page = 1; ; page++)
        {
            var text = Paging.Page(source, page, 300);
            pages.Add(text[..text.IndexOf("\n\n---", StringComparison.Ordinal)] + "\n");
            if (!text.Contains("Dalszy ciąg", StringComparison.Ordinal))
            {
                break;
            }
        }

        Assert.Equal(source, string.Concat(pages));
        Assert.Throws<ArgumentException>(() => Paging.Page(source, 999, 300));
    }
}
