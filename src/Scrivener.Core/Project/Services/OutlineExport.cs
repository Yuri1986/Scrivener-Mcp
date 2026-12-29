using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Project.Models;

namespace Scrivener.Core.Project.Services;

/// <summary>The outline as a table: structure, synopses, metadata and word counts.</summary>
public sealed class OutlineExport
{
    private readonly DocumentTexts _texts;

    public OutlineExport(DocumentTexts texts)
    {
        ArgumentNullException.ThrowIfNull(texts);

        _texts = texts;
    }

    /// <summary>Reads the name of a format; an unknown one is refused.</summary>
    public OutlineFormat Format(string name) => name?.Trim().ToUpperInvariant() switch
    {
        "CSV" => OutlineFormat.Csv,
        "MARKDOWN" => OutlineFormat.Markdown,
        _ => throw new ScrivenerException("Parameter format: markdown or csv."),
    };

    public string Export(ScrivenerProject project, OutlineFormat format, string? scope)
    {
        ArgumentNullException.ThrowIfNull(project);

        var csv = format == OutlineFormat.Csv;
        var d = project.Definitions;
        var rows = new List<string[]>
        {
            (string[])["Path", "Type", "Words", "Label", "Status", "Keywords", "In compile", .. d.CustomFields.Select(f => f.Title), "Synopsis"],
        };
        foreach (var item in project.ItemsIn(scope))
        {
            var custom = d.CustomFields.Select(f => item.CustomMetadata.TryGetValue(f.Id, out var raw) ? f.Display(raw) : "");
            rows.Add(
            [
                item.Path, item.Type, $"{_texts.CountWords(project, item)}", d.Label(item) ?? "", d.Status(item) ?? "",
                string.Join("; ", d.KeywordsOf(item)), item.IncludeInCompile ? "yes" : "no", .. custom, project.ReadSynopsis(item),
            ]);
        }

        var text = new StringBuilder();
        for (var i = 0; i < rows.Count; i++)
        {
            text.Append(csv
                ? string.Join(',', rows[i].Select(c => $"\"{c.Replace("\"", "\"\"", StringComparison.Ordinal)}\""))
                : $"| {string.Join(" | ", rows[i].Select(c => c.Replace("|", "\\|", StringComparison.Ordinal).ReplaceLineEndings(" ")))} |").Append('\n');
            if (i == 0 && !csv)
            {
                text.Append('|').AppendJoin("", rows[0].Select(_ => " --- |")).Append('\n');
            }
        }

        return text.ToString();
    }
}