using System.Globalization;
using System.Text;

using Scrivener.Core.Project.Models;
using Scrivener.Core.Text.Services;

namespace Scrivener.Core.Project.Services;

/// <summary>The text of documents the way a reader gets it: as Markdown, with word counts.</summary>
public sealed class DocumentTexts
{
    private readonly TextStatistics _statistics;

    public DocumentTexts(TextStatistics statistics)
    {
        ArgumentNullException.ThrowIfNull(statistics);

        _statistics = statistics;
    }

    /// <summary>One document as Markdown, with footnotes and comments.</summary>
    public string Document(ScrivenerProject project, BinderItem item, DocumentParts parts)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(item);

        var text = new StringBuilder();
        Append(text, project, item, "#", parts);
        return text.ToString();
    }

    /// <summary>A folder with all its documents, in binder order.</summary>
    public string Folder(ScrivenerProject project, BinderItem folder)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(folder);

        var text = new StringBuilder();
        AppendLevel(folder, 1);
        return text.ToString();

        void AppendLevel(BinderItem item, int level)
        {
            Append(text, project, item, new string('#', Math.Min(level, 6)), DocumentParts.None);
            foreach (var child in item.Children)
            {
                AppendLevel(child, level + 1);
            }
        }
    }

    /// <summary>Words of the content, counted like the bar under Scrivener's editor.</summary>
    public int CountWords(ScrivenerProject project, BinderItem item)
    {
        ArgumentNullException.ThrowIfNull(project);

        return _statistics.CountWords(project.ReadContent(item).PlainText);
    }

    /// <summary>Word counts of the documents in a scope, and their total.</summary>
    public string WordCounts(ScrivenerProject project, string? scope)
    {
        ArgumentNullException.ThrowIfNull(project);

        var counts = project.ItemsIn(scope).Select(i => (Item: i, Words: CountWords(project, i))).ToList();
        var text = new StringBuilder($"Total: {counts.Sum(c => c.Words)} words");
        text.Append(CultureInfo.InvariantCulture, $" (included in compile: {counts.Where(c => c.Item.IncludeInCompile).Sum(c => c.Words)})\n\n");
        text.AppendJoin('\n', counts.Where(c => c.Words > 0).Select(c => $"- {c.Item.Path}: {c.Words}"));
        return text.ToString();
    }

    private static void Append(StringBuilder text, ScrivenerProject project, BinderItem item, string heading, DocumentParts parts)
    {
        text.Append(CultureInfo.InvariantCulture, $"{heading} {item.Title}\n\n");
        Section("Synopsis", parts.HasFlag(DocumentParts.Synopsis) ? project.ReadSynopsis(item) : "");
        // Otherwise a PDF or an image would look like an empty document.
        Section(null, item.HasReadableText ? "" : $"_{item.Type} file: this server does not read its content._");
        Section(null, project.ReadContent(item).ToMarkdown(project.ReadComments(item)));
        Section("Notes", parts.HasFlag(DocumentParts.Notes) ? project.ReadNotes(item).ToMarkdown() : "");

        void Section(string? title, string content)
        {
            if (content.Length > 0)
            {
                text.Append(title is null ? "" : $"**{title}:**\n\n").Append(content).Append("\n\n");
            }
        }
    }
}