using System.ComponentModel;
using System.Globalization;
using System.Text;

using Microsoft.Extensions.Options;

using ModelContextProtocol.Server;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Common.Models;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Text.Abstractions;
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
    private readonly ITextStatistics _statistics;

    public ReadingTools(ProjectSession session, IOptions<ServerOptions> options, IPager pager, ITextStatistics statistics)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(pager);
        ArgumentNullException.ThrowIfNull(statistics);

        _session = session;
        _options = options;
        _pager = pager;
        _statistics = statistics;
    }

    [McpServerTool(Name = ToolNames.ReadDocument, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Content of one document as Markdown, with footnotes and comments.")]
    public string ReadDocument(
        [Description("UUID, title or path in the binder, e.g. Draft/Chapter 1/Scene 1")] string document,
        [Description("Include the synopsis")] bool includeSynopsis = false,
        [Description("Include the notes")] bool includeNotes = false,
        [Description("Page number of the result, from 1")] int page = 1) => _session.Use(project =>
    {
        var text = new StringBuilder();
        AppendDocument(text, project, project.Find(document), "#", includeSynopsis, includeNotes);
        return Page(text, page);
    });

    [McpServerTool(Name = ToolNames.ReadFolder, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("A chapter or folder with all its documents, in binder order, as Markdown.")]
    public string ReadFolder(
        [Description("UUID, title or path of the folder")] string folder,
        [Description("Page number of the result, from 1")] int page = 1) => _session.Use(project =>
    {
        var text = new StringBuilder();
        Append(project.Find(folder), 1);
        return Page(text, page);

        void Append(BinderItem item, int level)
        {
            AppendDocument(text, project, item, new string('#', Math.Min(level, 6)), false, false);
            foreach (var child in item.Children)
            {
                Append(child, level + 1);
            }
        }
    });

    [McpServerTool(Name = ToolNames.Search, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Searches for literal text in titles, content, synopses, notes, comments and footnotes. Returns paragraphs with their location.")]
    public string Search(
        [Description("Text to search for")] string query,
        [Description(ScopeDescription)] string scope = "all",
        [Description("Match case")] bool caseSensitive = false,
        [Description("How many paragraphs of context before and after a match")] int contextParagraphs = 0,
        [Description("Page number of the result, from 1")] int page = 1) => _session.Use(project =>
    {
        var needle = Required(query, nameof(query)).Normalize(NormalizationForm.FormC);
        var comparison = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var text = new StringBuilder();
        var hits = 0;
        foreach (var item in InScope(project, scope))
        {
            foreach (var (place, content) in Texts(project, item))
            {
                var paragraphs = content.Split('\n');
                var last = -1;
                for (var i = 0; i < paragraphs.Length; i++)
                {
                    if (!paragraphs[i].Normalize(NormalizationForm.FormC).Contains(needle, comparison))
                    {
                        continue;
                    }

                    hits++;
                    if (last < 0)
                    {
                        text.Append(CultureInfo.InvariantCulture, $"\n## {item.Path} — {place}\n`{item.Id}`\n");
                    }

                    var from = Math.Max(last + 1, i - Math.Max(0, contextParagraphs));
                    last = Math.Max(last, Math.Min(paragraphs.Length - 1, i + Math.Max(0, contextParagraphs)));
                    for (var line = from; line <= last; line++)
                    {
                        text.Append("> ").Append(paragraphs[line].Trim()).Append('\n');
                    }
                }
            }
        }

        return Page(text.Insert(0, $"Paragraphs with “{query}”: {hits}\n"), page);
    });

    [McpServerTool(Name = ToolNames.FindMentions, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("All sentences with a given term, for checking the consistency of characters, places and names. Covers inflected endings " +
        "(Borys → Borysem), but not changes of the word stem (łódź → łodzi): in that case give only the common beginning or search for each form separately.")]
    public string FindMentions(
        [Description("A name or the beginning of a word")] string term,
        [Description(ScopeDescription)] string scope = "all",
        [Description("Only this exact word, without endings")] bool wholeWord = false,
        [Description("Match case")] bool caseSensitive = false,
        [Description("Page number of the result, from 1")] int page = 1) => _session.Use(project =>
    {
        var pattern = _statistics.MentionPattern(
            Required(term, nameof(term)),
            (wholeWord ? MentionOptions.WholeWord : MentionOptions.None) | (caseSensitive ? MentionOptions.CaseSensitive : MentionOptions.None));
        var text = new StringBuilder();
        var hits = 0;
        foreach (var item in InScope(project, scope))
        {
            foreach (var (place, content) in Texts(project, item))
            {
                var sentences = _statistics.Sentences(content.Normalize(NormalizationForm.FormC)).Where(s => pattern.IsMatch(s)).ToList();
                if (sentences.Count > 0)
                {
                    hits += sentences.Count;
                    text.Append(CultureInfo.InvariantCulture, $"\n## {item.Path} — {place}\n`{item.Id}`\n").AppendJoin("", sentences.Select(s => $"- {s}\n"));
                }
            }
        }

        return Page(text.Insert(0, $"Sentences with “{term}”: {hits}\n"), page);
    });

    [McpServerTool(Name = ToolNames.WordCounts, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Word counts of documents and their total. Counts like the bar under Scrivener's editor; the Statistics window gives slightly different values.")]
    public string WordCounts(
        [Description(ScopeDescription)] string scope = "draft",
        [Description("Page number of the result, from 1")] int page = 1) => _session.Use(project =>
    {
        var counts = InScope(project, scope).Select(i => (Item: i, Words: project.CountWords(i))).ToList();
        var text = new StringBuilder($"Total: {counts.Sum(c => c.Words)} words");
        text.Append(CultureInfo.InvariantCulture, $" (included in compile: {counts.Where(c => c.Item.IncludeInCompile).Sum(c => c.Words)})\n\n");
        text.AppendJoin('\n', counts.Where(c => c.Words > 0).Select(c => $"- {c.Item.Path}: {c.Words}"));
        return Page(text, page);
    });

    internal static IEnumerable<BinderItem> InScope(ScrivenerProject project, string? scope) => scope?.Trim().ToUpperInvariant() switch
    {
        null or "" or "ALL" => project.Items(),
        "DRAFT" => project.Items().Where(i => i.IsInDraft),
        "RESEARCH" => project.Items().Where(i => i.Root.Type == BinderItemTypes.Research),
        _ => project.Find(scope).SelfAndDescendants(),
    };

    private static IEnumerable<(string Place, string Text)> Texts(ScrivenerProject project, BinderItem item)
    {
        yield return ("title", item.Title);
        yield return ("content", project.ReadContent(item).PlainText);
        yield return ("synopsis", project.ReadSynopsis(item));
        yield return ("notes", project.ReadNotes(item).PlainText);
        foreach (var comment in project.ReadComments(item).Values)
        {
            yield return (comment.IsFootnote ? "footnote" : "comment", comment.Text);
        }
    }

    private static void AppendDocument(
        StringBuilder text, ScrivenerProject project, BinderItem item, string heading, bool includeSynopsis, bool includeNotes)
    {
        text.Append(CultureInfo.InvariantCulture, $"{heading} {item.Title}\n\n");
        Section("Synopsis", includeSynopsis ? project.ReadSynopsis(item) : "");
        // Otherwise a PDF or an image would look like an empty document.
        Section(null, item.HasReadableText ? "" : $"_{item.Type} file: this server does not read its content._");
        Section(null, project.ReadContent(item).ToMarkdown(project.ReadComments(item)));
        Section("Notes", includeNotes ? project.ReadNotes(item).ToMarkdown() : "");

        void Section(string? title, string content)
        {
            if (content.Length > 0)
            {
                text.Append(title is null ? "" : $"**{title}:**\n\n").Append(content).Append("\n\n");
            }
        }
    }

    private static string Required(string value, string name) =>
        string.IsNullOrWhiteSpace(value) ? throw new ScrivenerException($"The parameter {name} must not be empty.") : value;

    private string Page(StringBuilder text, int page) => _pager.Page(text.ToString().TrimEnd(), page, _options.Value.MaxResultChars);
}