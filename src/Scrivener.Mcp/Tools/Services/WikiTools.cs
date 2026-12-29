using System.ComponentModel;

using Microsoft.Extensions.Options;

using ModelContextProtocol.Server;

using Scrivener.Core.Common.Models;
using Scrivener.Core.Configuration.Models;
using Scrivener.Mcp.Hosting.Abstractions;
using Scrivener.Mcp.Hosting.Services;
using Scrivener.Wiki.Storage.Abstractions;


namespace Scrivener.Mcp.Tools.Services;

/// <summary>Reading the local wiki.</summary>
[McpServerToolType]
public sealed class WikiTools
{
    private const string FolderDescription = "Folder in the wiki, e.g. Characters; empty = the whole wiki";

    private readonly WikiSession _wiki;
    private readonly ProjectSession _session;
    private readonly IOptions<ServerOptions> _options;
    private readonly IPager _pager;
    private readonly IWikiCatalog _catalog;

    public WikiTools(WikiSession wiki, ProjectSession session, IOptions<ServerOptions> options, IPager pager, IWikiCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(wiki);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(pager);
        ArgumentNullException.ThrowIfNull(catalog);

        _wiki = wiki;
        _session = session;
        _options = options;
        _pager = pager;
        _catalog = catalog;
    }

    [McpServerTool(Name = ToolNames.WikiList, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Articles in the wiki: path, title, tags, summary and link to a Scrivener document.")]
    public string List(
        [Description(FolderDescription)] string? folder = null,
        [Description("Only articles with this tag; “a” also covers “a/b”")] string? tag = null,
        [Description("Page number of the result, from 1")] int page = 1) =>
        _wiki.Use(store => Page(_catalog.List(store, folder, tag, _session.Current), page));

    [McpServerTool(Name = ToolNames.WikiRead, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("A wiki article verbatim, including front matter, preceded by a list of its links to other articles.")]
    public string Read(
        [Description("Path relative to the wiki directory, e.g. Characters/Ala.md")] string path,
        [Description("Page number of the result, from 1")] int page = 1) =>
        _wiki.Use(store => Page(_catalog.Read(store, path, _session.Current), page));

    [McpServerTool(Name = ToolNames.WikiSearch, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Searches for literal text in wiki articles, including front matter and paths. Returns the matching lines.")]
    public string Search(
        [Description("Text to search for")] string query,
        [Description(FolderDescription)] string? folder = null,
        [Description("Match case")] bool caseSensitive = false,
        [Description("Page number of the result, from 1")] int page = 1) => _wiki.Use(store =>
            Page(_catalog.Search(store, query, folder, caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase), page));

    private string Page(string text, int page) => _pager.Page(text.TrimEnd(), page, _options.Value.MaxResultChars);
}
