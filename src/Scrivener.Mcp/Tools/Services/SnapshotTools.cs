using System.ComponentModel;
using System.Globalization;
using System.Text;

using Microsoft.Extensions.Options;

using ModelContextProtocol.Server;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Common.Models;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Rtf.Models;
using Scrivener.Core.Text.Abstractions;
using Scrivener.Mcp.Hosting.Abstractions;
using Scrivener.Mcp.Hosting.Services;


namespace Scrivener.Mcp.Tools.Services;

/// <summary>Document snapshots and the project integrity check.</summary>
[McpServerToolType]
public sealed class SnapshotTools
{
    private const string SnapshotIdDescription = "Snapshot identifier from list_snapshots";

    private readonly ProjectSession _session;
    private readonly ProjectAccess _access;
    private readonly IOptions<ServerOptions> _options;
    private readonly IPager _pager;
    private readonly IIntegrityCheck _integrity;
    private readonly ITextStatistics _statistics;
    private readonly ITextDiff _diff;

    public SnapshotTools(ProjectSession session, ProjectAccess access, IOptions<ServerOptions> options, IPager pager, IIntegrityCheck integrity, ITextStatistics statistics, ITextDiff diff)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(access);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(pager);
        ArgumentNullException.ThrowIfNull(integrity);
        ArgumentNullException.ThrowIfNull(statistics);
        ArgumentNullException.ThrowIfNull(diff);

        _session = session;
        _access = access;
        _options = options;
        _pager = pager;
        _integrity = integrity;
        _statistics = statistics;
        _diff = diff;
    }

    [McpServerTool(Name = ToolNames.ListSnapshots, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Snapshots of one document or the whole project, from the oldest: identifier, date, title and word count.")]
    public string ListSnapshots(
        [Description("UUID, title or path of a document; empty = the whole project")] string? document = null,
        [Description("Page number of the result, from 1")] int page = 1) => _session.Use(project =>
    {
        var items = project.ItemsWithTrash().ToLookup(i => i.Id, StringComparer.OrdinalIgnoreCase);
        var text = new StringBuilder();
        var count = 0;
        foreach (var id in string.IsNullOrWhiteSpace(document) ? project.Snapshots.DocumentIds() : [project.Find(document).Id])
        {
            text.Append(CultureInfo.InvariantCulture, $"\n## {items[id].FirstOrDefault()?.Path ?? "(the document is no longer in the binder)"}\n");
            try
            {
                foreach (var snapshot in project.Snapshots.Of(id))
                {
                    count++;
                    text.Append(CultureInfo.InvariantCulture, $"- `{snapshot.Id}` {snapshot.Title ?? "(no entry in the index)"} — ")
                        .Append(snapshot.HasFile
                            ? $"{_statistics.CountWords(project.Snapshots.Read(snapshot).PlainText)} words\n"
                            : "the content file is missing\n");
                }
            }
            catch (ScrivenerException e)
            {
                // One damaged file must not hide the snapshots of other documents.
                text.Append("- ").Append(e.Message).Append('\n');
            }
        }

        return Page(text.Insert(0, $"Snapshots: {count}\n"), page);
    });

    [McpServerTool(Name = ToolNames.ReadSnapshot, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Content of a snapshot as Markdown, with the footnotes and comments of that time.")]
    public string ReadSnapshot(
        [Description(SnapshotIdDescription)] string snapshotId,
        [Description("Page number of the result, from 1")] int page = 1) => _session.Use(project =>
    {
        var snapshot = project.Snapshots.Find(snapshotId);
        var content = project.Snapshots.Read(snapshot).ToMarkdown(project.Snapshots.ReadComments(snapshot));
        return Page(new StringBuilder($"# {snapshot.Title ?? snapshot.Stamp}\n\n{content}"), page);
    });

    [McpServerTool(Name = ToolNames.CompareSnapshot, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("What has changed in a document since a snapshot. Compares the text, footnotes and comments, without formatting. " +
        "Lines: “- ” removed paragraph, “+ ” added, “~ ” changed, with [-removed-] and {+added+} inside; ¶ is a paragraph boundary.")]
    public string CompareSnapshot(
        [Description(SnapshotIdDescription)] string snapshotId,
        [Description("Page number of the result, from 1")] int page = 1) => _session.Use(project =>
    {
        var snapshot = project.Snapshots.Find(snapshotId);
        var item = project.ItemsWithTrash().FirstOrDefault(i => string.Equals(i.Id, snapshot.DocumentId, StringComparison.OrdinalIgnoreCase))
            ?? throw new ScrivenerException("The document of this snapshot is no longer in the binder, so there is nothing to compare with. Use read_snapshot to see the content.");
        var before = project.Snapshots.Read(snapshot);
        var after = project.ReadContent(item);
        var difference = _diff.Render(
            WithComments(before, project.Snapshots.ReadComments(snapshot)), WithComments(after, project.ReadComments(item)));
        return Page(new StringBuilder(
            $"# {item.Path}\n\nSnapshot “{snapshot.Title ?? snapshot.Stamp}” → current version. " +
            $"Words: {_statistics.CountWords(before.PlainText)} → {_statistics.CountWords(after.PlainText)}.\n\n" +
            (difference.Length > 0 ? difference : "The text is identical. Formatting was not compared.")), page);
    });

    [McpServerTool(Name = ToolNames.VerifyIntegrity, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Looks for damage in the project: missing or duplicate UUIDs, missing and unreadable files, orphaned data and snapshot directories. " +
        "Repairs nothing.")]
    public string VerifyIntegrity([Description("Page number of the result, from 1")] int page = 1) => _session.Use(project =>
    {
        var problems = _integrity.Run(project);
        var text = new StringBuilder();
        if (_access.GetOpenState(project.DirectoryPath) is OpenState.Open or OpenState.Locked)
        {
            text.Append("The project is open in Scrivener, so some warnings may come from a save in progress. Only the result after closing it is reliable.\n\n");
        }

        text.Append(CultureInfo.InvariantCulture,
            $"Items checked: {project.ItemsWithTrash().Count()}. Errors: {Of(ProblemSeverity.Error).Count()}, warnings: {Of(ProblemSeverity.Warning).Count()}.\n");
        Append("Errors", ProblemSeverity.Error);
        Append("Warnings", ProblemSeverity.Warning);
        return Page(text, page);

        IEnumerable<IntegrityProblem> Of(ProblemSeverity severity) => problems.Where(p => p.Severity == severity);

        void Append(string title, ProblemSeverity severity)
        {
            if (Of(severity).Any())
            {
                text.Append(CultureInfo.InvariantCulture, $"\n## {title}\n").AppendJoin("", Of(severity).Select(p => $"- {p.Message}\n"));
            }
        }
    });

    private static string WithComments(RtfDocument content, IReadOnlyDictionary<string, DocumentComment> comments) => string.Join(
        '\n', comments.Values.Select(c => $"[{(c.IsFootnote ? "footnote" : "comment")}] {c.Text}").Prepend(content.PlainText));

    private string Page(StringBuilder text, int page) => _pager.Page(text.ToString().TrimEnd(), page, _options.Value.MaxResultChars);
}