using System.ComponentModel;
using System.Reflection;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using Scrivener.Core.Configuration;
using Scrivener.Core.Model;
using Scrivener.Core.Project;
using Scrivener.Core.Text;
using Scrivener.Core.Writing;
using Scrivener.Mcp.Hosting;
using Scrivener.Mcp.Updates;

namespace Scrivener.Mcp.Tools;

/// <summary>Projekt jako całość: wyszukiwanie, otwieranie, struktura, stan serwera.</summary>
[McpServerToolType]
public sealed class ProjectTools(ProjectSession session, ProjectAccess access, ProjectWriter writer, WikiSession wiki, WikiReminder reminder, IOptions<ServerOptions> options, IServiceProvider services)
{
    [McpServerTool(Name = "find_projects", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Szuka projektów Scrivenera (.scriv) w skonfigurowanych katalogach ProjectRoots.")]
    public IReadOnlyList<string> FindProjects() => ProjectSession.Guard(access.FindProjects);

    [McpServerTool(Name = "open_project", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Wybiera projekt do dalszej pracy. Zmiany zapisane w Scrivenerze są potem widoczne same, bez ponownego otwierania.")]
    public ProjectInfo OpenProject([Description("Pełna ścieżka folderu .scriv")] string path) =>
        ProjectSession.Guard(() => Describe(session.Open(path)));

    [McpServerTool(Name = "server_status", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Stan serwera: bieżący projekt, czy jest otwarty w Scrivenerze, czy zapisy są włączone, katalogi, wersja i ostatnie zmiany.")]
    public ServerStatus GetServerStatus() => ProjectSession.Guard(() =>
    {
        var o = options.Value;
        return new ServerStatus(
            typeof(ProjectTools).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "?",
            session.Current is { } project ? Describe(project) : null,
            o.AllowWrites,
            [.. o.ProjectRoots],
            o.WikiRoot,
            o.WikiDialect,
            wiki.Warnings(),
            session.Current is { } opened ? [.. writer.History(opened).TakeLast(5).Select(ChangeSummary.From)] : [],
            services.GetService<UpdateMonitor>()?.Notice,
            services.GetService<UpdateMonitor>()?.Failure);
    });

    [McpServerTool(Name = "project_overview", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Przegląd projektu: struktura z liczbą słów, etykietą, statusem, synopsą i pierwszym zdaniem każdego dokumentu. Bez kosza.")]
    public string ProjectOverview([Description("Numer strony wyniku, od 1")] int page = 1) => session.Use(project =>
    {
        var text = new StringBuilder($"# {project.Name}\n\n");
        foreach (var root in project.Roots.Where(r => r.Type != BinderItemTypes.Trash))
        {
            Append(root, 0);
        }

        return Paging.Page(text.ToString(), page, options.Value.MaxResultChars);

        void Append(BinderItem item, int depth)
        {
            var indent = new string(' ', depth * 2);
            var content = project.ReadContent(item).PlainText;
            string?[] facts =
            [
                $"{TextTools.CountWords(content)} słów",
                project.Definitions.Label(item),
                project.Definitions.Status(item),
                item.IsInDraft && !item.IncludeInCompile ? "poza kompilacją" : null,
            ];
            text.Append(indent).Append("- **").Append(item.Title).Append("** (")
                .AppendJoin("; ", facts.Where(f => f is not null)).Append(") `").Append(item.Id).Append("`\n");
            AppendLine("Synopsa: ", project.ReadSynopsis(item).ReplaceLineEndings(" "));
            AppendLine("Początek: ", TextTools.Sentences(content).FirstOrDefault() ?? "");
            foreach (var child in item.Children)
            {
                Append(child, depth + 1);
            }

            void AppendLine(string label, string value)
            {
                if (value.Length > 0)
                {
                    text.Append(indent).Append("  ").Append(label).Append(value).Append('\n');
                }
            }
        }
    });

    [McpServerTool(Name = "get_binder", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Drzewo bindera: tytuły, typy i UUID. Pokazuje też kosz.")]
    public string GetBinder(
        [Description("UUID, tytuł albo ścieżka folderu; puste = cały projekt")] string? folder = null,
        [Description("Ile poziomów w głąb; 0 = bez ograniczeń")] int depth = 0,
        [Description("Numer strony wyniku, od 1")] int page = 1) => session.Use(project =>
    {
        var text = new StringBuilder();
        foreach (var item in string.IsNullOrWhiteSpace(folder) ? project.Roots : [project.Find(folder)])
        {
            Append(item, 0);
        }

        return Paging.Page(text.ToString(), page, options.Value.MaxResultChars);

        void Append(BinderItem item, int level)
        {
            text.Append(' ', level * 2).Append("- ").Append(item.Title.Length > 0 ? item.Title : "(bez tytułu)")
                .Append(" [").Append(item.Type).Append("] `").Append(item.Id).Append('`');
            if (depth > 0 && level + 1 >= depth && item.Children.Count > 0)
            {
                text.Append(" (elementów w środku: ").Append(item.SelfAndDescendants().Count() - 1).Append(")\n");
                return;
            }

            text.Append('\n');
            foreach (var child in item.Children)
            {
                Append(child, level + 1);
            }
        }
    });

    private ProjectInfo Describe(ScrivenerProject project) => new(
        project.Name,
        project.DirectoryPath,
        access.GetOpenState(project.DirectoryPath) switch
        {
            OpenState.Open => "otwarty w Scrivenerze (istnieje Files/user.lock)",
            OpenState.Locked => "zablokowany, choć Scrivener tu nie działa: Files/user.lock został po awarii albo projekt jest otwarty " +
                "na innym komputerze. Po awarii otwórz projekt w Scrivenerze i zamknij go normalnie.",
            OpenState.ScrivenerRunning => "zamknięty, ale Scrivener działa",
            _ => "zamknięty",
        },
        project.Items().Count(),
        ProjectAccess.GetWarnings(project.DirectoryPath),
        reminder.Pending(project));
}

public sealed record ProjectInfo(string Name, string Path, string State, int ItemCount, IReadOnlyList<string> Warnings, string? Reminder);

public sealed record ServerStatus(
    string Version,
    ProjectInfo? Project,
    bool AllowWrites,
    IReadOnlyList<string> ProjectRoots,
    string? WikiRoot,
    string WikiDialect,
    IReadOnlyList<string> WikiWarnings,
    IReadOnlyList<ChangeSummary> RecentChanges,
    string? Update,
    string? UpdateCheckError);
