using System.ComponentModel;

using Microsoft.Extensions.Options;

using ModelContextProtocol.Server;

using Scrivener.Core.Common.Models;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Text.Models;
using Scrivener.Mcp.Hosting.Abstractions;
using Scrivener.Mcp.Hosting.Services;

namespace Scrivener.Mcp.Tools.Services;

/// <summary>Reading and searching text.</summary>
[McpServerToolType]
public sealed class ReadingTools
{
    private const string ScopeDescription =
        "all = the whole project without the trash (default), draft = manuscript, research = research, or the UUID, title or path of a folder";

    private readonly ProjectSession _session;
    private readonly IOptions<ServerOptions> _options;
    private readonly IPager _pager;
    private readonly IDocumentTexts _texts;
    private readonly IProjectSearch _search;

    public ReadingTools(ProjectSession session, IOptions<ServerOptions> options, IPager pager, IDocumentTexts texts, IProjectSearch search)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(pager);
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(search);

        _session = session;
        _options = options;
        _pager = pager;
        _texts = texts;
        _search = search;
    }

    [McpServerTool(Name = ToolNames.ReadDocument, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Content of one document as Markdown, with footnotes and comments.")]
    public string ReadDocument(
        [Description("UUID, title or path in the binder, e.g. Draft/Chapter 1/Scene 1")] string document,
        [Description("Include the synopsis")] bool includeSynopsis = false,
        [Description("Include the notes")] bool includeNotes = false,
        [Description("Page number of the result, from 1")] int page = 1) => _session.Use(project => Page(
            _texts.Document(
                project, project.Find(document),
                (includeSynopsis ? DocumentParts.Synopsis : DocumentParts.None) | (includeNotes ? DocumentParts.Notes : DocumentParts.None)),
            page));

    [McpServerTool(Name = ToolNames.ReadFolder, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("A chapter or folder with all its documents, in binder order, as Markdown.")]
    public string ReadFolder(
        [Description("UUID, title or path of the folder")] string folder,
        [Description("Page number of the result, from 1")] int page = 1) =>
        _session.Use(project => Page(_texts.Folder(project, project.Find(folder)), page));

    [McpServerTool(Name = ToolNames.Search, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Searches for literal text in titles, content, synopses, notes, comments and footnotes. Returns paragraphs with their location.")]
    public string Search(
        [Description("Text to search for")] string query,
        [Description(ScopeDescription)] string scope = "all",
        [Description("Match case")] bool caseSensitive = false,
        [Description("How many paragraphs of context before and after a match")] int contextParagraphs = 0,
        [Description("Page number of the result, from 1")] int page = 1) => _session.Use(project => Page(
            _search.Paragraphs(project, query, scope, caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase, contextParagraphs),
            page));

    [McpServerTool(Name = ToolNames.FindMentions, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("All sentences with a given term, for checking the consistency of characters, places and names. Covers inflected endings " +
        "(Borys → Borysem), but not changes of the word stem (łódź → łodzi): in that case give only the common beginning or search for each form separately.")]
    public string FindMentions(
        [Description("A name or the beginning of a word")] string term,
        [Description(ScopeDescription)] string scope = "all",
        [Description("Only this exact word, without endings")] bool wholeWord = false,
        [Description("Match case")] bool caseSensitive = false,
        [Description("Page number of the result, from 1")] int page = 1) => _session.Use(project => Page(
            _search.Mentions(
                project, term, scope,
                (wholeWord ? MentionOptions.WholeWord : MentionOptions.None) | (caseSensitive ? MentionOptions.CaseSensitive : MentionOptions.None)),
            page));

    [McpServerTool(Name = ToolNames.WordCounts, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Word counts of documents and their total. Counts like the bar under Scrivener's editor; the Statistics window gives slightly different values.")]
    public string WordCounts(
        [Description(ScopeDescription)] string scope = "draft",
        [Description("Page number of the result, from 1")] int page = 1) =>
        _session.Use(project => Page(_texts.WordCounts(project, scope), page));

    private string Page(string text, int page) => _pager.Page(text.TrimEnd(), page, _options.Value.MaxResultChars);
}