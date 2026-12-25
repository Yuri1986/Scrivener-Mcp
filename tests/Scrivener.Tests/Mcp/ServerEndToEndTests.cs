using System.Diagnostics;
using System.IO.Compression;
using System.Text;

using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Mcp.Hosting.Services;
using Scrivener.Mcp.Updates.Models;
using Scrivener.Mcp.Updates.Services;
using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Mcp;

/// <summary>
/// Starts the real server process and talks to it over stdio, like Claude Desktop.
/// The variable SCRIVENER_E2E_EXE points to a published exe: the package workflow uses it to test the file that goes into the release.
/// </summary>
public sealed class ServerEndToEndTests : IAsyncLifetime
{
    private static readonly string[] WritingTools =
    [
        "add_keywords", "append_note", "create_page", "export_to_wiki", "import_from_wiki", "pull_from_wiki", "push_to_wiki", "remove_keywords", "set_custom_metadata", "set_label", "set_status", "set_synopsis",
        "undo_last_change", "unlink", "update_page",
    ];

    private static readonly string[] NewKeywords = ["fresh trope ż"];

    private static readonly string[] AdditiveTools = ["add_keywords", "append_note", "create_page", "export_to_wiki", "import_from_wiki"];

    private static readonly string[] ReadingTools =
    [
        "compare_snapshot", "export_outline", "find_mentions", "find_projects", "get_binder", "get_metadata", "link_status", "list_metadata_definitions",
        "list_snapshots", "open_project", "project_overview", "query_by_metadata", "read_document", "read_folder", "read_snapshot", "search",
        "server_status", "verify_integrity", "wiki_list", "wiki_read", "wiki_search",
        "word_counts",
    ];

    private static readonly string? PublishedExe = Environment.GetEnvironmentVariable("SCRIVENER_E2E_EXE") is { Length: > 0 } path ? path : null;

    private readonly TestProject _files = new();
    private McpClient _client = null!;

    public async ValueTask InitializeAsync() => _client = await Connect(checkForUpdates: false, PublishedExe);

    private Task<McpClient> Connect(bool checkForUpdates, string? exe) => McpClient.CreateAsync(
        new StdioClientTransport(new StdioClientTransportOptions
        {
            Name = "scrivener",
            Command = exe ?? "dotnet",
            Arguments = PublishedExe is null ? [Path.Combine(AppContext.BaseDirectory, "ScrivenerMcp.dll")] : [],
            EnvironmentVariables = new Dictionary<string, string?>
            {
                ["SCRIVENERMCP_ProjectRoots__0"] = _files.Root,
                ["SCRIVENERMCP_AllowWrites"] = "true",
                ["SCRIVENERMCP_BackupDirectory"] = Path.Combine(_files.Root, "backups"),
                ["SCRIVENERMCP_WikiRoot"] = Path.Combine(TestProject.FixturesDirectory, "wiki", "wikilinks"),
                ["SCRIVENERMCP_WikiDialect"] = "wikilinks",
                ["SCRIVENERMCP_CheckForUpdates"] = checkForUpdates ? "true" : "false",
                // Invalid update settings must not stop the server or its tools. The server will not check such a channel over the network.
                ["SCRIVENERMCP_UpdateChannel"] = "unknown",
                ["SCRIVENERMCP_GitHubToken"] = "secret token ż",
            },
        }),
        cancellationToken: TestContext.Current.CancellationToken);

    public async ValueTask DisposeAsync()
    {
        await _client.DisposeAsync();
        _files.Dispose();
    }

    private async Task<(string Text, bool IsError)> Call(string tool, Dictionary<string, object?>? arguments = null)
    {
        var result = await _client.CallToolAsync(tool, arguments, cancellationToken: TestContext.Current.CancellationToken);
        return (string.Concat(result.Content.OfType<TextContentBlock>().Select(c => c.Text)), result.IsError == true);
    }

    [Fact]
    public async Task Tools_AreMarkedReadOnlyOrDestructive()
    {
        var tools = await _client.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(ReadingTools.Concat(WritingTools).Order(StringComparer.Ordinal), tools.Select(t => t.Name).Order(StringComparer.Ordinal));
        Assert.All(tools, t =>
        {
            Assert.Equal(!WritingTools.Contains(t.Name), t.ProtocolTool.Annotations?.ReadOnlyHint);
            Assert.Equal(WritingTools.Except(AdditiveTools).Contains(t.Name), t.ProtocolTool.Annotations?.DestructiveHint);
            Assert.False(t.ProtocolTool.Annotations?.OpenWorldHint);
        });
    }

    [Theory]
    [InlineData("project_overview", null, null, "Synopsis: Ala wypływa z przystani")]
    [InlineData("get_binder", null, null, "Do usunięcia [Text]")]
    [InlineData("read_document", "document", "Scena 1: Żółta łódź", "**łodzią**")]
    [InlineData("read_document", "document", "E698DD3D-5DD5-46B0-A76D-AF39BFE4EEB7", "_Image file: this server does not read its content._")]
    [InlineData("read_folder", "folder", "Rozdział 2 - Środek", "Wspomnienie z dzieciństwa")]
    [InlineData("search", "query", "PRZYPIS ĄĘ", "Paragraphs with “PRZYPIS ĄĘ”: 1")]
    [InlineData("search", "query", "macierzanka", "— notes")]
    [InlineData("find_mentions", "term", "Borys", "konfliktu z Borysem")]
    [InlineData("get_metadata", "document", "Scena 1: Żółta łódź", "żeglarstwo")]
    [InlineData("list_metadata_definitions", null, null, "zmierzch")]
    [InlineData("query_by_metadata", "keyword", "łódź ćma", "Scena 3a: Wspomnienie")]
    [InlineData("export_outline", "format", "csv", "Scena 3a: Wspomnienie\",\"Text\",\"12\"")]
    [InlineData("export_outline", "format", "markdown", "| --- |")]
    [InlineData("list_snapshots", null, null, "/2026-12-21-22-22-05+0100` Wersja ąę 1 — ")]
    [InlineData("list_snapshots", "document", "Scena 2: Łąka nad Wisłoką", "Snapshots: 1")]
    [InlineData("read_snapshot", "snapshotId", TestProject.Scene1 + "/2026-12-21-22-22-05+0100", "Przypis ąę: zmyślony.")]
    [InlineData("compare_snapshot", "snapshotId", TestProject.Scene1 + "/2026-12-21-22-22-25+0100", "The text is identical")]
    [InlineData("compare_snapshot", "snapshotId", TestProject.Scene1 + "/2026-12-21-22-22-05+0100", "Snapshot “Wersja ąę 1” → current version")]
    [InlineData("wiki_list", "tag", "rzeka", "Articles: 1\n\n- Postacie/Ala.md — Ala; tags: postać, rzeka/przewoźnicy, żółty")]
    [InlineData("wiki_list", "folder", "Archiwum", "- Archiwum/Stare/Borys.md — Borys")]
    [InlineData("wiki_read", "path", "Postacie/Ala", "Links: Postacie/Borys.md; Miejsca/Gród Żmijowy.md; Nieistniejący (no such article)")]
    [InlineData("wiki_search", "query", "callout", "Matches for “callout”: 2")]
    [InlineData("link_status", null, null, "Links: 0")]
    [InlineData("verify_integrity", null, null, "Errors: 0")]
    [InlineData("word_counts", null, null, "Total: 119 words (included in compile: 107)")]
    public async Task ReadTools_ReturnFixtureContent(string tool, string? name, string? value, string expected)
    {
        var (text, isError) = await Call(tool, name is null ? null : new() { [name] = value });

        Assert.False(isError, text);
        Assert.Contains(expected, text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OpenProject_ReportsStateAndRefusesOutsideRoots()
    {
        var (text, isError) = await Call("open_project", new() { ["path"] = _files.DirectoryPath });
        Assert.False(isError, text);
        Assert.Contains("Przykład Testowy", text, StringComparison.Ordinal);

        (text, isError) = await Call("open_project", new() { ["path"] = Path.GetTempPath() });
        Assert.True(isError);
        Assert.Contains("outside ProjectRoots", text, StringComparison.Ordinal);

        (text, isError) = await Call("server_status");
        Assert.False(isError, text);

        (text, isError) = await Call("pull_from_wiki", new() { ["all"] = true });
        Assert.False(isError, text);
        Assert.Contains("There is nothing to pull", text, StringComparison.Ordinal);

        (text, isError) = await Call("unlink", new() { ["document"] = TestProject.Scene1 });
        Assert.True(isError);
        Assert.Contains("is not linked", text, StringComparison.Ordinal);

        (text, isError) = await Call("query_by_metadata", new() { ["label"] = "POV: Nobody" });
        Assert.True(isError);
        Assert.Contains("POV: Borys", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WritingTools_ChangeProjectAndUndo()
    {
        var (text, isError) = await Call("set_synopsis", new() { ["document"] = TestProject.Scene2, ["text"] = "New źrenica" });
        Assert.False(isError, text);
        (text, isError) = await Call("add_keywords", new() { ["document"] = TestProject.Scene2, ["keywords"] = NewKeywords });
        Assert.False(isError, text);
        Assert.Contains("\"createdKeywords\":[\"fresh trope ż\"]", text, StringComparison.Ordinal);

        (text, _) = await Call("get_metadata", new() { ["document"] = TestProject.Scene2 });
        Assert.Contains("New źrenica", text, StringComparison.Ordinal);
        Assert.Contains("fresh trope ż", text, StringComparison.Ordinal);
        (text, _) = await Call("server_status");
        Assert.Contains("add_keywords", text, StringComparison.Ordinal);

        (text, isError) = await Call("undo_last_change");
        Assert.False(isError, text);
        (text, _) = await Call("get_metadata", new() { ["document"] = TestProject.Scene2 });
        Assert.DoesNotContain("fresh trope ż", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Pages_AreCreatedAndUpdatedOnlyInServerFolder()
    {
        var (text, isError) = await Call("create_page", new() { ["title"] = "Postać: Żaneta", ["content"] = "# Żaneta\n\n> quote" });
        Assert.False(isError, text);
        Assert.Contains("Claude Folder/Postać: Żaneta", text, StringComparison.Ordinal);
        (text, isError) = await Call("update_page", new() { ["document"] = "Postać: Żaneta", ["content"] = "Second version" });
        Assert.False(isError, text);
        (text, _) = await Call("read_document", new() { ["document"] = "Postać: Żaneta" });
        Assert.Contains("Second version", text, StringComparison.Ordinal);

        (text, isError) = await Call("update_page", new() { ["document"] = TestProject.Scene1, ["content"] = "x", ["overwrite"] = true });
        Assert.True(isError);
        Assert.Contains("in the manuscript", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UpdateTool_ExistsOnlyWhenEnabled()
    {
        await using var updating = await Connect(checkForUpdates: true, PublishedExe);
        var tools = await updating.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken);

        var tool = Assert.Single(tools, t => t.Name == "install_update");
        Assert.True(tool.ProtocolTool.Annotations?.DestructiveHint);
        Assert.False(tool.ProtocolTool.Annotations?.ReadOnlyHint);
        Assert.True(tool.ProtocolTool.Annotations?.OpenWorldHint);
        Assert.Equal(ReadingTools.Length + WritingTools.Length + 1, tools.Count);

        var refused = await updating.CallToolAsync(
            "install_update", new Dictionary<string, object?> { ["version"] = "newest" }, cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(refused.IsError);
        Assert.Contains("is not a version number", refused.Content.OfType<TextContentBlock>().Single().Text, StringComparison.Ordinal);

        var status = await updating.CallToolAsync("server_status", cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotEqual(true, status.IsError);
        Assert.DoesNotContain("secret", status.Content.OfType<TextContentBlock>().Single().Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task VersionCommand_PrintsOnlyVersion()
    {
        var (output, exitCode) = await RunCommand(PublishedExe, "--version");

        Assert.Equal(0, exitCode);
        Assert.Matches(@"^[0-9]+\.[0-9]+\.[0-9]+(-[a-z]+(\.[0-9]+)?)?\r?\n$", output);
    }

    /// <summary>
    /// Replaces the published exe under a running server. The server must keep responding although another file has its name:
    /// without loading the libraries in advance it crashed on the first new tool.
    /// </summary>
    [Fact]
    public async Task RunningExe_SurvivesReplacement()
    {
        Assert.SkipWhen(PublishedExe is null || !OperatingSystem.IsWindows(), "Requires a published exe on Windows (Package workflow).");
        var directory = Directory.CreateTempSubdirectory("scrivener exe ").FullName;
        try
        {
            var exe = Path.Combine(directory, "ScrivenerMcp.exe");
            var previous = Path.Combine(directory, "ScrivenerMcp.previous.exe");
            File.Copy(PublishedExe!, exe);
            await File.WriteAllTextAsync(previous, "another file", TestContext.Current.CancellationToken);
            await using (var running = await Connect(checkForUpdates: false, exe))
            {
                var (output, exitCode) = await RunCommand(exe, "rollback");
                Assert.True(exitCode == 0, output);
                Assert.Equal("another file", await File.ReadAllTextAsync(exe, TestContext.Current.CancellationToken));

                foreach (var tool in new[] { "project_overview", "wiki_list", "link_status", "verify_integrity" })
                {
                    var result = await running.CallToolAsync(tool, cancellationToken: TestContext.Current.CancellationToken);
                    Assert.NotEqual(true, result.IsError);
                }

                // Return from the kept file when the current exe does not start.
                (output, exitCode) = await RunCommand(previous, "rollback");
                Assert.True(exitCode == 0, output);
            }

            Assert.Equal(0, (await RunCommand(exe, "--version")).ExitCode);
        }
        finally
        {
            TestParts.Retry.Run(() => Directory.Delete(directory, recursive: true));
        }
    }

    [Fact]
    public async Task RunningExe_SeesVersionInstalledUnderItsName()
    {
        Assert.SkipWhen(PublishedExe is null || !OperatingSystem.IsWindows(), "Requires a published exe on Windows (Package workflow).");
        var directory = Directory.CreateTempSubdirectory("scrivener exe ").FullName;
        try
        {
            var exe = Path.Combine(directory, "ScrivenerMcp.exe");
            File.Copy(PublishedExe!, exe);

            // The same exe with another version of the same length in its resource. It only has to be read, not started.
            var content = await File.ReadAllBytesAsync(exe, TestContext.Current.CancellationToken);
            var current = new ExeVersionReader(TestParts.Files).Read(exe)!;
            var key = Encoding.Unicode.GetBytes("ProductVersion\0");
            var changed = content.AsSpan().IndexOf([.. key, .. Encoding.Unicode.GetBytes("\0" + current)]);
            changed = changed >= 0 ? changed + key.Length + 2 : content.AsSpan().IndexOf([.. key, .. Encoding.Unicode.GetBytes(current)]) + key.Length;
            Encoding.Unicode.GetBytes("7.0.1+".PadRight(current.Length, '0')).CopyTo(content, changed);
            var next = Path.Combine(directory, "ScrivenerMcp.previous.exe");
            await File.WriteAllBytesAsync(next, content, TestContext.Current.CancellationToken);
            Assert.StartsWith("7.0.1+", new ExeVersionReader(TestParts.Files).Read(next), StringComparison.Ordinal);

            await using var running = await Connect(checkForUpdates: true, exe);
            Assert.DoesNotContain("already installed", await Status(), StringComparison.Ordinal);

            var (output, exitCode) = await RunCommand(exe, "rollback");
            Assert.True(exitCode == 0, output);
            Assert.Contains("7.0.1 is already installed", await Status(), StringComparison.Ordinal);

            async Task<string> Status()
            {
                var result = await running.CallToolAsync("server_status", cancellationToken: TestContext.Current.CancellationToken);
                return string.Concat(result.Content.OfType<TextContentBlock>().Select(c => c.Text));
            }
        }
        finally
        {
            TestParts.Retry.Run(() => Directory.Delete(directory, recursive: true));
        }
    }

    [Fact]
    public async Task PublishedExe_InstallsFromPackage()
    {
        Assert.SkipWhen(PublishedExe is null || !OperatingSystem.IsWindows(), "Requires a published exe on Windows (Package workflow).");
        var directory = Directory.CreateTempSubdirectory("scrivener exe ").FullName;
        try
        {
            var exe = Path.Combine(directory, "ScrivenerMcp.exe");
            await File.WriteAllTextAsync(exe, "old version", TestContext.Current.CancellationToken);
            using var package = new MemoryStream();
            using (var zip = new ZipArchive(package, ZipArchiveMode.Create, leaveOpen: true))
            {
                zip.CreateEntryFromFile(PublishedExe!, "ScrivenerMcp.exe", CompressionLevel.Fastest);
            }

            var version = ReleaseVersion.Parse((await RunCommand(PublishedExe, "--version")).Output);
            var installer = new UpdateInstallerFactory(new ExeVersionReader(TestParts.Files), new ExeRunner(), TestParts.Retry).ForPublishedExe(exe);
            await Assert.ThrowsAsync<ScrivenerException>(() =>
                installer.InstallAsync(version with { Major = 99 }, package.ToArray(), TestContext.Current.CancellationToken));
            Assert.Equal("old version", await File.ReadAllTextAsync(exe, TestContext.Current.CancellationToken));

            await installer.InstallAsync(version, package.ToArray(), TestContext.Current.CancellationToken);
            Assert.Equal(version, installer.Installed);
            Assert.Equal("old version", await File.ReadAllTextAsync(installer.PreviousPath, TestContext.Current.CancellationToken));
        }
        finally
        {
            TestParts.Retry.Run(() => Directory.Delete(directory, recursive: true));
        }
    }

    private static async Task<(string Output, int ExitCode)> RunCommand(string? exe, string argument)
    {
        using var process = Process.Start(new ProcessStartInfo(exe ?? "dotnet",
            exe is null ? [Path.Combine(AppContext.BaseDirectory, "ScrivenerMcp.dll"), argument] : [argument])
        {
            RedirectStandardOutput = true,
            StandardOutputEncoding = Encoding.UTF8,
            CreateNoWindow = true,
        })!;
        var output = await process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);
        return (output, process.ExitCode);
    }

    [Fact]
    public void Paging_ReturnsWholeTextInParts()
    {
        var source = string.Concat(Enumerable.Range(0, 100).Select(i => $"line {i} 🙂🙂🙂\n"));
        var pages = new List<string>();
        for (var page = 1; ; page++)
        {
            var text = new Pager().Page(source, page, 300);
            pages.Add(text[..text.IndexOf("\n\n---", StringComparison.Ordinal)] + "\n");
            if (!text.Contains("Continued", StringComparison.Ordinal))
            {
                break;
            }
        }

        Assert.Equal(source, string.Concat(pages));
        Assert.Throws<ArgumentException>(() => new Pager().Page(source, 999, 300));
    }
}