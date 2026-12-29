using System.ComponentModel;
using System.Text;

using Microsoft.Extensions.Options;

using ModelContextProtocol.Server;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Common.Models;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Mcp.Hosting.Abstractions;
using Scrivener.Mcp.Hosting.Services;
using Scrivener.Mcp.Tools.Models;
using Scrivener.Wiki.Exchange.Models;
using Scrivener.Wiki.Exchange.Services;
using Scrivener.Wiki.Storage.Abstractions;
using Scrivener.Wiki.Synchronization.Models;
using Scrivener.Wiki.Synchronization.Services;


namespace Scrivener.Mcp.Tools.Services;

/// <summary>Exchange of articles between the wiki and the project.</summary>
[McpServerToolType]
public sealed class WikiExchangeTools
{
    private const string Requirements = " Requires AllowWrites=true and the project closed in Scrivener. Can be undone with undo_last_change.";
    private const string DocumentDescription = "UUID, title or path in the binder";

    private readonly ProjectSession _session;
    private readonly WikiSession _wiki;
    private readonly WikiExchange _exchange;
    private readonly WikiSync _sync;
    private readonly WikiLinks _links;
    private readonly WikiReminder _reminder;
    private readonly IOptions<ServerOptions> _options;
    private readonly IPager _pager;

    public WikiExchangeTools(
        ProjectSession session, WikiSession wiki, WikiExchange exchange, WikiSync sync, WikiLinks links, WikiReminder reminder,
        IOptions<ServerOptions> options, IPager pager)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(wiki);
        ArgumentNullException.ThrowIfNull(exchange);
        ArgumentNullException.ThrowIfNull(sync);
        ArgumentNullException.ThrowIfNull(links);
        ArgumentNullException.ThrowIfNull(reminder);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(pager);

        _session = session;
        _wiki = wiki;
        _exchange = exchange;
        _sync = sync;
        _links = links;
        _reminder = reminder;
        _options = options;
        _pager = pager;
    }

    [McpServerTool(Name = ToolNames.ImportFromWiki, ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Creates a document in the project from a wiki article (in the WikiFolderTitle folder) and links it to the article. " +
        "The summary becomes the synopsis, and the tags become keywords. Links to articles that are already in the project become clickable. Only the scrivener block in front matter is added to the article." + Requirements)]
    public ImportSummary Import(
        [Description("Article path relative to the wiki directory, e.g. Characters/Ala.md")] string wikiPath,
        [Description("Subfolder in the wiki folder of the binder: UUID, title or path. An unknown title creates a subfolder")] string? parent = null) =>
        Use((project, store) =>
        {
            var result = ImportSummary.From(_exchange.Import(project, store, wikiPath, parent));
            // The new article may be a link target in documents imported earlier.
            return result with { Reminder = _reminder.Pending(project) };
        });

    [McpServerTool(Name = ToolNames.ExportToWiki, ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Creates a new wiki article from a document outside the manuscript and links the two. Does not overwrite an existing article." + Requirements)]
    public ExportResult Export(
        [Description(DocumentDescription)] string document,
        [Description("Path of the new article; empty = the document title in the main wiki directory")] string? wikiPath = null) =>
        Use((project, store) => _exchange.Export(project, store, document, wikiPath));

    [McpServerTool(Name = ToolNames.Unlink, ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Removes the link between a document and its wiki article. The content stays on both sides." + Requirements)]
    public ExportResult Unlink([Description(DocumentDescription)] string document) =>
        Use((project, store) => _exchange.Unlink(project, store, document));

    [McpServerTool(Name = ToolNames.LinkStatus, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("State of the links to the wiki: in sync, to pull (the wiki changed), to push deliberately (Scrivener changed), conflict, broken.")]
    public string Status(
        [Description(DocumentDescription + "; empty = all")] string? document = null,
        [Description("Article path, instead of a document")] string? wikiPath = null,
        [Description("Page number of the result, from 1")] int page = 1) => Use((project, store) =>
    {
        var pairs = _links.Status(project, store, document, wikiPath);
        var text = new StringBuilder($"Links: {pairs.Count}\n");
        foreach (var group in pairs.GroupBy(p => p.State).OrderByDescending(g => g.Key))
        {
            text.Append("\n## ").Append(group.Key switch
            {
                LinkState.Synced => "In sync",
                LinkState.Pull => "To pull (the wiki changed)",
                LinkState.Push => "To push deliberately (Scrivener changed)",
                LinkState.Conflict => "Conflict (both sides changed)",
                _ => "Broken link",
            }).Append('\n').AppendJoin("", group.Select(p => $"- {p.Document} ↔ {p.WikiPath}{(p.Detail.Length > 0 ? $" — {p.Detail}" : "")}\n"));
        }

        return _pager.Page(text.ToString().TrimEnd(), page, _options.Value.MaxResultChars);
    });

    [McpServerTool(Name = ToolNames.PullFromWiki, ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Updates a linked document from its wiki article: content, synopsis and keywords. Give document or all=true. " +
        "When both sides have changed, it overwrites nothing and shows the difference; then use resolve_differences." + Requirements)]
    public string Pull(
        [Description(DocumentDescription)] string? document = null,
        [Description("true = all documents whose article has changed or whose look can be refreshed")] bool all = false,
        [Description("true discards the changes made in Scrivener; only with the author's consent and only for one document. When both sides match, loads the article again, e.g. after an image file was replaced")] bool force = false) => Use((project, store) =>
    {
        if (all == !string.IsNullOrWhiteSpace(document) || (all && force))
        {
            throw new ScrivenerException("Give document or all=true. The force parameter works only with document.");
        }

        if (!all)
        {
            return Describe(_sync.Pull(project, store, document!, force ? OtherSideChanges.Discard : OtherSideChanges.Protect));
        }

        var attempts = _sync.PullAll(project, store);
        return attempts.Count == 0
            ? "There is nothing to pull from the wiki."
            : Shortened(string.Join('\n', attempts.Select(a => $"- {a.Pair.Document} ↔ {a.Pair.WikiPath}: {(a.Result is { } result ? Outcome(result) : a.Refusal)}")));
    });

    [McpServerTool(Name = ToolNames.PushToWiki, ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Transfers changes from a document to its existing wiki article. The wiki is the source of truth, so call it without confirm first, " +
        "show the author the preview and repeat with confirm=true only once they agree. Unchanged paragraphs keep their form from the wiki." + Requirements)]
    public string Push(
        [Description(DocumentDescription)] string document,
        [Description("false = preview only; true = write, with the author's consent")] bool confirm = false,
        [Description("true discards the changes made in the wiki; only with the author's consent")] bool force = false,
        [Description("Page number of the preview, from 1")] int page = 1) =>
        Use((project, store) =>
        {
            var result = _sync.Push(project, store, document, confirm ? PushStep.Write : PushStep.Preview, force ? OtherSideChanges.Discard : OtherSideChanges.Protect);
            return confirm ? Describe(result) : _pager.Page(Text(result), page, _options.Value.MaxResultChars);
        });

    [McpServerTool(Name = ToolNames.ResolveDifferences, ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Settles the differences between a linked document and its wiki article one by one. Call it first with the document alone: it writes nothing and returns " +
        "a numbered list with both versions of each place, and the version of the list. Show the author the whole list and ask which side to keep for each number. " +
        "Never choose for them: sometimes the wiki is current, sometimes Scrivener. Then call it again with version and every number in fromWiki or fromScrivener; " +
        "one common version is written to both sides." + Requirements)]
    public string Resolve(
        [Description(DocumentDescription)] string document,
        [Description("Version of the list that the author has seen; empty = only list the differences")] string? version = null,
        [Description("Numbers for which the author keeps the version from the wiki")] int[]? fromWiki = null,
        [Description("Numbers for which the author keeps the version from Scrivener")] int[]? fromScrivener = null,
        [Description("Page number of the list, from 1")] int page = 1) => Use((project, store) =>
    {
        int[] wiki = fromWiki ?? [], scrivener = fromScrivener ?? [];
        return string.IsNullOrWhiteSpace(version) && wiki.Length + scrivener.Length == 0
            ? _pager.Page(Text(_sync.Compare(project, store, document)), page, _options.Value.MaxResultChars)
            : Describe(_sync.Resolve(project, store, document, version, wiki, scrivener));
    });

    private static string Text(ArticleComparison comparison)
    {
        var status = comparison.Status;
        var text = new StringBuilder($"{status.Document} ↔ {status.WikiPath}\n");
        if (status.State == LinkState.Synced)
        {
            return text.Append("There are no differences.").ToString();
        }

        text.Append("Version of the list: ").Append(comparison.Version).Append('\n').Append(comparison.Differences.Count == 0
            ? "Both sides changed in the same way. Call again with this version and no numbers to record that."
            : $"Differences: {comparison.Differences.Count}. Nothing was written. Ask the author which side to keep for each.");
        foreach (var difference in comparison.Differences)
        {
            var place = difference.Part switch
            {
                ArticlePart.Content => difference.Heading.Length > 0 ? $"content, under “{difference.Heading}”" : "content",
                ArticlePart.Title => "title",
                ArticlePart.Synopsis => "synopsis",
                _ => "keywords",
            };
            var changed = difference.ChangedIn switch
            {
                ChangedIn.Wiki => "changed in the wiki",
                ChangedIn.Scrivener => "changed in Scrivener",
                _ => "changed on both sides",
            };
            text.Append("\n\n## ").Append(difference.Number).Append(". ").Append(place).Append(" (").Append(changed).Append(")\n")
                .Append("Wiki: ").Append(Shown(difference.Wiki)).Append("\nScrivener: ").Append(Shown(difference.Scrivener));
        }

        return text.ToString();

        static string Shown(string version) => version.Length == 0 ? "(nothing)" : version.Contains('\n', StringComparison.Ordinal) ? "\n" + version : version;
    }

    private string Describe(SyncResult result) => Shortened(Text(result));

    /// <summary>The result of a write has no pages: asking for the next one would repeat the write.</summary>
    private string Shortened(string text) => text.Length <= _options.Value.MaxResultChars
        ? text
        : text[.._options.Value.MaxResultChars] + "\n… (shortened; the whole text is in the change journal)";

    private static string Text(SyncResult result) =>
        $"{result.Document} ↔ {result.WikiPath}\n{Outcome(result)}" + (result.Difference.Length > 0 ? $"\n\nChanges in the article:\n{result.Difference}" : "");

    private static string Outcome(SyncResult result) => result.Outcome switch
    {
        SyncOutcome.Unchanged => "no change: both sides match",
        SyncOutcome.Refreshed => "refreshed the look of the document; the content did not change",
        SyncOutcome.Updated => "updated the document." +
            (result.ArticleTitle is { } title ? $" The article title is “{title}”; the server does not change titles in the binder." : ""),
        SyncOutcome.Conflict => "CONFLICT: both sides have changed, so nothing was overwritten. Neither side is right by default. " +
            $"List the differences with {ToolNames.ResolveDifferences} and ask the author which side to keep for each.",
        SyncOutcome.Preview => (result.State == LinkState.Conflict ? "CONFLICT: both sides have changed. " : "") +
            "Preview, nothing was written. Show it to the author and, once they agree, call again with confirm=true" +
            (result.State is LinkState.Push ? "." : " and force=true to discard the changes from the wiki."),
        SyncOutcome.Written => "written to the wiki",
        _ => "written; both sides now have the same version",
    };

    private T Use<T>(Func<ScrivenerProject, IWikiStore, T> operation) =>
        _wiki.Use(store => _session.Use(project => operation(project, store)));
}