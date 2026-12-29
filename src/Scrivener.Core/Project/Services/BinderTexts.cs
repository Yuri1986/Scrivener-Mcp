using System.Text;

using Scrivener.Core.Project.Models;
using Scrivener.Core.Text.Services;

namespace Scrivener.Core.Project.Services;

/// <summary>The structure of the project as text.</summary>
public sealed class BinderTexts
{
    private readonly TextStatistics _statistics;

    public BinderTexts(TextStatistics statistics)
    {
        ArgumentNullException.ThrowIfNull(statistics);

        _statistics = statistics;
    }

    /// <summary>The structure with the word count, label, status, synopsis and first sentence of each document. Without the trash.</summary>
    public string Overview(ScrivenerProject project)
    {
        ArgumentNullException.ThrowIfNull(project);

        var text = new StringBuilder($"# {project.Name}\n\n");
        foreach (var root in project.Roots.Where(r => r.Type != BinderItemTypes.Trash))
        {
            Append(root, 0);
        }

        return text.ToString();

        void Append(BinderItem item, int depth)
        {
            var indent = new string(' ', depth * 2);
            var content = project.ReadContent(item).PlainText;
            string?[] facts =
            [
                $"{_statistics.CountWords(content)} words",
                project.Definitions.Label(item),
                project.Definitions.Status(item),
                item.IsInDraft && !item.IncludeInCompile ? "not in compile" : null,
            ];
            text.Append(indent).Append("- **").Append(item.Title).Append("** (")
                .AppendJoin("; ", facts.Where(f => f is not null)).Append(") `").Append(item.Id).Append("`\n");
            AppendLine("Synopsis: ", project.ReadSynopsis(item).ReplaceLineEndings(" "));
            AppendLine("Beginning: ", _statistics.Sentences(content).FirstOrDefault() ?? "");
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
    }

    /// <summary>The binder tree with titles, types and UUIDs, including the trash.</summary>
    /// <param name="project">Project.</param>
    /// <param name="folder">UUID, title or path of a folder; nothing = the whole project.</param>
    /// <param name="depth">How many levels deep; 0 = no limit.</param>
    public string Tree(ScrivenerProject project, string? folder, int depth)
    {
        ArgumentNullException.ThrowIfNull(project);

        var text = new StringBuilder();
        foreach (var item in string.IsNullOrWhiteSpace(folder) ? project.Roots : [project.Find(folder)])
        {
            Append(item, 0);
        }

        return text.ToString();

        void Append(BinderItem item, int level)
        {
            text.Append(' ', level * 2).Append("- ").Append(item.Title.Length > 0 ? item.Title : "(untitled)")
                .Append(" [").Append(item.Type).Append("] `").Append(item.Id).Append('`');
            if (depth > 0 && level + 1 >= depth && item.Children.Count > 0)
            {
                text.Append(" (items inside: ").Append(item.SelfAndDescendants().Count() - 1).Append(")\n");
                return;
            }

            text.Append('\n');
            foreach (var child in item.Children)
            {
                Append(child, level + 1);
            }
        }
    }
}