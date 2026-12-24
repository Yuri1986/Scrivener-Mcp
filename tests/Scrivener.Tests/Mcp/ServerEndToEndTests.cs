using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Scrivener.Mcp.Hosting;
using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Mcp;

/// <summary>
/// Uruchamia prawdziwy proces serwera i rozmawia z nim po stdio, tak jak Claude Desktop.
/// Zmienna SCRIVENER_E2E_EXE wskazuje opublikowany exe: workflow paczki sprawdza nim plik, który trafi do wydania.
/// </summary>
public sealed class ServerEndToEndTests : IAsyncLifetime
{
    private static readonly string[] WritingTools =
    [
        "add_keywords", "append_note", "create_page", "export_to_wiki", "import_from_wiki", "pull_from_wiki", "push_to_wiki", "remove_keywords", "set_custom_metadata", "set_label", "set_status", "set_synopsis",
        "undo_last_change", "unlink", "update_page",
    ];

    private static readonly string[] NewKeywords = ["świeży trop"];

    private static readonly string[] AdditiveTools = ["add_keywords", "append_note", "create_page", "export_to_wiki", "import_from_wiki"];

    private static readonly string[] ReadingTools =
    [
        "compare_snapshot", "export_outline", "find_mentions", "find_projects", "get_binder", "get_metadata", "link_status", "list_metadata_definitions",
        "list_snapshots", "open_project", "project_overview", "query_by_metadata", "read_document", "read_folder", "read_snapshot", "search",
        "server_status", "verify_integrity", "wiki_list", "wiki_read", "wiki_search",
        "word_counts",
    ];

    private static readonly string? PublishedExe = Environment.GetEnvironmentVariable("SCRIVENER_E2E_EXE") is { Length: > 0 } path ? path : null;

    private readonly TestProject files = new();
    private McpClient client = null!;

    public async ValueTask InitializeAsync() => client = await McpClient.CreateAsync(
        new StdioClientTransport(new StdioClientTransportOptions
        {
            Name = "scrivener",
            Command = PublishedExe ?? "dotnet",
            Arguments = PublishedExe is null ? [Path.Combine(AppContext.BaseDirectory, "ScrivenerMcp.dll")] : [],
            EnvironmentVariables = new Dictionary<string, string?>
            {
                ["SCRIVENERMCP_ProjectRoots__0"] = files.Root,
                ["SCRIVENERMCP_AllowWrites"] = "true",
                ["SCRIVENERMCP_BackupDirectory"] = Path.Combine(files.Root, "kopie"),
                ["SCRIVENERMCP_WikiRoot"] = Path.Combine(TestProject.FixturesDirectory, "wiki", "wikilinks"),
                ["SCRIVENERMCP_WikiDialect"] = "wikilinks",
            },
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

        Assert.Equal(ReadingTools.Concat(WritingTools).Order(StringComparer.Ordinal), tools.Select(t => t.Name).Order(StringComparer.Ordinal));
        Assert.All(tools, t =>
        {
            Assert.Equal(!WritingTools.Contains(t.Name), t.ProtocolTool.Annotations?.ReadOnlyHint);
            Assert.Equal(WritingTools.Except(AdditiveTools).Contains(t.Name), t.ProtocolTool.Annotations?.DestructiveHint);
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
    [InlineData("list_snapshots", null, null, "/2026-12-21-22-22-05+0100` Wersja ąę 1 — ")]
    [InlineData("list_snapshots", "document", "Scena 2: Łąka nad Wisłoką", "Snapshotów: 1")]
    [InlineData("read_snapshot", "snapshotId", TestProject.Scene1 + "/2026-12-21-22-22-05+0100", "Przypis ąę: zmyślony.")]
    [InlineData("compare_snapshot", "snapshotId", TestProject.Scene1 + "/2026-12-21-22-22-25+0100", "Tekst jest identyczny")]
    [InlineData("compare_snapshot", "snapshotId", TestProject.Scene1 + "/2026-12-21-22-22-05+0100", "Snapshot „Wersja ąę 1” → bieżąca wersja")]
    [InlineData("wiki_list", "tag", "rzeka", "Artykułów: 1\n\n- Postacie/Ala.md — Ala; tagi: postać, rzeka/przewoźnicy, żółty")]
    [InlineData("wiki_list", "folder", "Archiwum", "- Archiwum/Stare/Borys.md — Borys")]
    [InlineData("wiki_read", "path", "Postacie/Ala", "Linki: Postacie/Borys.md; Miejsca/Gród Żmijowy.md; Nieistniejący (nie ma takiego artykułu)")]
    [InlineData("wiki_search", "query", "callout", "Trafień „callout”: 2")]
    [InlineData("link_status", null, null, "Powiązań: 0")]
    [InlineData("verify_integrity", null, null, "Błędów: 0")]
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

        (text, isError) = await Call("server_status");
        Assert.False(isError, text);

        (text, isError) = await Call("pull_from_wiki", new() { ["all"] = true });
        Assert.False(isError, text);
        Assert.Contains("Nie ma nic do pobrania", text, StringComparison.Ordinal);

        (text, isError) = await Call("unlink", new() { ["document"] = TestProject.Scene1 });
        Assert.True(isError);
        Assert.Contains("nie jest powiązany", text, StringComparison.Ordinal);

        (text, isError) = await Call("query_by_metadata", new() { ["label"] = "POV: Nikt" });
        Assert.True(isError);
        Assert.Contains("POV: Borys", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WritingTools_ChangeProjectAndUndo()
    {
        var (text, isError) = await Call("set_synopsis", new() { ["document"] = TestProject.Scene2, ["text"] = "Nowa źrenica" });
        Assert.False(isError, text);
        (text, isError) = await Call("add_keywords", new() { ["document"] = TestProject.Scene2, ["keywords"] = NewKeywords });
        Assert.False(isError, text);
        Assert.Contains("\"createdKeywords\":[\"świeży trop\"]", text, StringComparison.Ordinal);

        (text, _) = await Call("get_metadata", new() { ["document"] = TestProject.Scene2 });
        Assert.Contains("Nowa źrenica", text, StringComparison.Ordinal);
        Assert.Contains("świeży trop", text, StringComparison.Ordinal);
        (text, _) = await Call("server_status");
        Assert.Contains("add_keywords", text, StringComparison.Ordinal);

        (text, isError) = await Call("undo_last_change");
        Assert.False(isError, text);
        (text, _) = await Call("get_metadata", new() { ["document"] = TestProject.Scene2 });
        Assert.DoesNotContain("świeży trop", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Pages_AreCreatedAndUpdatedOnlyInServerFolder()
    {
        var (text, isError) = await Call("create_page", new() { ["title"] = "Postać: Żaneta", ["content"] = "# Żaneta\n\n> cytat" });
        Assert.False(isError, text);
        Assert.Contains("Od Claude/Postać: Żaneta", text, StringComparison.Ordinal);
        (text, isError) = await Call("update_page", new() { ["document"] = "Postać: Żaneta", ["content"] = "Druga wersja" });
        Assert.False(isError, text);
        (text, _) = await Call("read_document", new() { ["document"] = "Postać: Żaneta" });
        Assert.Contains("Druga wersja", text, StringComparison.Ordinal);

        (text, isError) = await Call("update_page", new() { ["document"] = TestProject.Scene1, ["content"] = "x", ["overwrite"] = true });
        Assert.True(isError);
        Assert.Contains("manuskrypcie", text, StringComparison.Ordinal);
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
