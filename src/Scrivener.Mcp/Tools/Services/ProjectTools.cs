using System.ComponentModel;
using System.Reflection;

using Microsoft.Extensions.Options;

using ModelContextProtocol.Server;

using Scrivener.Core.Common.Models;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Services;
using Scrivener.Mcp.Hosting.Abstractions;
using Scrivener.Mcp.Hosting.Services;
using Scrivener.Mcp.Tools.Models;
using Scrivener.Mcp.Updates.Abstractions;


namespace Scrivener.Mcp.Tools.Services;

/// <summary>The project as a whole: finding, opening, structure, server status.</summary>
[McpServerToolType]
public sealed class ProjectTools
{
    private readonly ProjectSession _session;
    private readonly ProjectAccess _access;
    private readonly ProjectState _state;
    private readonly WikiSession _wiki;
    private readonly WikiReminder _reminder;
    private readonly IOptions<ServerOptions> _options;
    private readonly IUpdateStatus _updates;
    private readonly IPager _pager;
    private readonly IBinderTexts _binder;
    private readonly ChangeHistory _history;

    public ProjectTools(
        ProjectSession session, ProjectAccess access, ProjectState state, WikiSession wiki, WikiReminder reminder, IOptions<ServerOptions> options,
        IUpdateStatus updates, IPager pager, IBinderTexts binder, ChangeHistory history)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(access);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(wiki);
        ArgumentNullException.ThrowIfNull(reminder);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(updates);
        ArgumentNullException.ThrowIfNull(pager);
        ArgumentNullException.ThrowIfNull(binder);
        ArgumentNullException.ThrowIfNull(history);

        _session = session;
        _access = access;
        _state = state;
        _wiki = wiki;
        _reminder = reminder;
        _options = options;
        _updates = updates;
        _pager = pager;
        _binder = binder;
        _history = history;
    }

    [McpServerTool(Name = ToolNames.FindProjects, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Finds Scrivener projects (.scriv) in the configured ProjectRoots directories.")]
    public IReadOnlyList<string> FindProjects() => _access.FindProjects();

    [McpServerTool(Name = ToolNames.OpenProject, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Selects the project to work on. Changes saved in Scrivener then show up by themselves, without opening it again.")]
    public ProjectInfo OpenProject([Description("Full path of the .scriv folder")] string path) =>
        Describe(_session.Open(path));

    [McpServerTool(Name = ToolNames.ServerStatus, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Server status: the current project, whether it is open in Scrivener, whether writes are enabled, directories, version and recent changes.")]
    public ServerStatus GetServerStatus()
    {
        var o = _options.Value;
        return new ServerStatus(
            typeof(ProjectTools).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "?",
            _session.Current is { } project ? Describe(project) : null,
            o.AllowWrites,
            [.. o.ProjectRoots],
            o.WikiRoot,
            o.WikiDialect,
            _wiki.Warnings(),
            _session.Current is { } opened ? [.. _history.History(opened).TakeLast(5).Select(ChangeSummary.From)] : [],
            _updates.Status,
            _updates.Failure)
        {
            AllowManuscriptEdits = o.AllowManuscriptEdits,
        };
    }

    [McpServerTool(Name = ToolNames.ProjectOverview, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Project overview: the structure with the word count, label, status, synopsis and first sentence of each document. Without the trash.")]
    public string ProjectOverview([Description("Page number of the result, from 1")] int page = 1) =>
        _session.Use(project => _pager.Page(_binder.Overview(project), page, _options.Value.MaxResultChars));

    [McpServerTool(Name = ToolNames.GetBinder, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Binder tree: titles, types and UUIDs. Shows the trash too.")]
    public string GetBinder(
        [Description("UUID, title or path of a folder; empty = the whole project")] string? folder = null,
        [Description("How many levels deep; 0 = no limit")] int depth = 0,
        [Description("Page number of the result, from 1")] int page = 1) =>
        _session.Use(project => _pager.Page(_binder.Tree(project, folder, depth), page, _options.Value.MaxResultChars));

    private ProjectInfo Describe(ScrivenerProject project) => new(
        project.Name,
        project.DirectoryPath,
        _state.GetOpenState(project.DirectoryPath) switch
        {
            OpenState.Open => "open in Scrivener (Files/user.lock exists)",
            OpenState.Locked => "locked, although Scrivener is not running here: Files/user.lock is left over from a crash or the project is open " +
                "on another computer. After a crash, open the project in Scrivener and close it normally.",
            OpenState.ScrivenerRunning => "closed, but Scrivener is running",
            _ => "closed",
        },
        project.Items().Count(),
        [.. _state.GetWarnings(project.DirectoryPath), .. UnfinishedChange(project)],
        _reminder.Pending(project));

    private IEnumerable<string> UnfinishedChange(ScrivenerProject project) => !_history.HasUnfinishedChange(project)
        ? []
        : ["The server's last write to this project was interrupted, so the project may hold a part of it. The next write by the server first returns " +
            "the project to the state from before that write. Tell the author not to edit the project in Scrivener until then."];
}