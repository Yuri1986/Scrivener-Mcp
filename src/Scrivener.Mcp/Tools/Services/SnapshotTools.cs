using System.ComponentModel;
using System.Globalization;
using System.Text;

using Microsoft.Extensions.Options;

using ModelContextProtocol.Server;

using Scrivener.Core.Common.Models;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Mcp.Hosting.Abstractions;
using Scrivener.Mcp.Hosting.Services;


namespace Scrivener.Mcp.Tools.Services;

/// <summary>Document snapshots and the project integrity check.</summary>
[McpServerToolType]
public sealed class SnapshotTools
{
    private const string SnapshotIdDescription = "Snapshot identifier from list_snapshots";

    private readonly ProjectSession _session;
    private readonly ProjectState _state;
    private readonly IOptions<ServerOptions> _options;
    private readonly IPager _pager;
    private readonly IIntegrityCheck _integrity;
    private readonly ISnapshotTexts _snapshots;

    public SnapshotTools(
        ProjectSession session, ProjectState state, IOptions<ServerOptions> options, IPager pager, IIntegrityCheck integrity, ISnapshotTexts snapshots)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(pager);
        ArgumentNullException.ThrowIfNull(integrity);
        ArgumentNullException.ThrowIfNull(snapshots);

        _session = session;
        _state = state;
        _options = options;
        _pager = pager;
        _integrity = integrity;
        _snapshots = snapshots;
    }

    [McpServerTool(Name = ToolNames.ListSnapshots, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Snapshots of one document or the whole project, from the oldest: identifier, date, title and word count.")]
    public string ListSnapshots(
        [Description("UUID, title or path of a document; empty = the whole project")] string? document = null,
        [Description("Page number of the result, from 1")] int page = 1) =>
        _session.Use(project => Page(_snapshots.List(project, document), page));

    [McpServerTool(Name = ToolNames.ReadSnapshot, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Content of a snapshot as Markdown, with the footnotes and comments of that time.")]
    public string ReadSnapshot(
        [Description(SnapshotIdDescription)] string snapshotId,
        [Description("Page number of the result, from 1")] int page = 1) =>
        _session.Use(project => Page(_snapshots.Read(project, snapshotId), page));

    [McpServerTool(Name = ToolNames.CompareSnapshot, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("What has changed in a document since a snapshot. Compares the text, footnotes and comments, without formatting. " +
        "Lines: “- ” removed paragraph, “+ ” added, “~ ” changed, with [-removed-] and {+added+} inside; ¶ is a paragraph boundary.")]
    public string CompareSnapshot(
        [Description(SnapshotIdDescription)] string snapshotId,
        [Description("Page number of the result, from 1")] int page = 1) =>
        _session.Use(project => Page(_snapshots.Compare(project, snapshotId), page));

    [McpServerTool(Name = ToolNames.VerifyIntegrity, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Looks for damage in the project: missing or duplicate UUIDs, missing and unreadable files, orphaned data and snapshot directories. " +
        "Repairs nothing.")]
    public string VerifyIntegrity([Description("Page number of the result, from 1")] int page = 1) => _session.Use(project =>
    {
        var problems = _integrity.Run(project);
        var text = new StringBuilder();
        if (_state.GetOpenState(project.DirectoryPath) is OpenState.Open or OpenState.Locked)
        {
            text.Append("The project is open in Scrivener, so some warnings may come from a save in progress. Only the result after closing it is reliable.\n\n");
        }

        text.Append(CultureInfo.InvariantCulture,
            $"Items checked: {project.ItemsWithTrash().Count()}. Errors: {Of(ProblemSeverity.Error).Count()}, warnings: {Of(ProblemSeverity.Warning).Count()}.\n");
        Append("Errors", ProblemSeverity.Error);
        Append("Warnings", ProblemSeverity.Warning);
        return Page(text.ToString(), page);

        IEnumerable<IntegrityProblem> Of(ProblemSeverity severity) => problems.Where(p => p.Severity == severity);

        void Append(string title, ProblemSeverity severity)
        {
            if (Of(severity).Any())
            {
                text.Append(CultureInfo.InvariantCulture, $"\n## {title}\n").AppendJoin("", Of(severity).Select(p => $"- {p.Message}\n"));
            }
        }
    });

    private string Page(string text, int page) => _pager.Page(text.TrimEnd(), page, _options.Value.MaxResultChars);
}