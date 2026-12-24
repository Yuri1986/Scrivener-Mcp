using System.ComponentModel;
using System.Text;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using Scrivener.Core;
using Scrivener.Core.Configuration;
using Scrivener.Core.Model;
using Scrivener.Core.Project;
using Scrivener.Mcp.Hosting;

namespace Scrivener.Mcp.Tools;

/// <summary>Labels, statuses, keywords, custom fields and the outline.</summary>
[McpServerToolType]
public sealed class MetadataTools(ProjectSession session, IOptions<ServerOptions> options)
{
    [McpServerTool(Name = "get_metadata", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Document metadata: label, status, keywords, custom fields, inclusion in compile, dates, synopsis.")]
    public DocumentMetadata GetMetadata([Description("UUID, title or path")] string document) =>
        session.Use(project => Describe(project, project.Find(document)));

    [McpServerTool(Name = "list_metadata_definitions", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Labels, statuses, keywords and custom fields defined in the project.")]
    public MetadataDefinitions ListMetadataDefinitions() => session.Use(project =>
    {
        var d = project.Definitions;
        return new MetadataDefinitions(
            [.. d.Labels.Where(l => l.Id != ProjectDefinitions.NoneId).Select(l => l.Title)],
            [.. d.Statuses.Where(s => s.Id != ProjectDefinitions.NoneId).Select(s => s.Title)],
            [.. d.Keywords.Select(k => k.Title)],
            [.. d.CustomFields.Select(f => new CustomField(f.Title, f.Type, [.. f.Options.Select(o => o.Title)]))]);
    });

    [McpServerTool(Name = "query_by_metadata", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Documents that meet all the given conditions, e.g. all scenes with a given POV label. Without the trash.")]
    public IReadOnlyList<DocumentMetadata> QueryByMetadata(
        [Description("Label name")] string? label = null,
        [Description("Status name")] string? status = null,
        [Description("Keyword")] string? keyword = null,
        [Description("Name of a custom field; without customValue = the field has any value")] string? customField = null,
        [Description("Value of the custom field")] string? customValue = null) => session.Use<IReadOnlyList<DocumentMetadata>>(project =>
    {
        if (label is null && status is null && keyword is null && customField is null)
        {
            throw new ScrivenerException("Provide at least one condition: label, status, keyword or customField.");
        }

        var d = project.Definitions;
        // A typo in a name should be an error, not an empty result.
        Known(label, d.Labels.Select(x => x.Title), "label");
        Known(status, d.Statuses.Select(x => x.Title), "status");
        Known(keyword, d.Keywords.Select(x => x.Title), "keyword");
        Known(customField, d.CustomFields.Select(x => x.Title), "custom field");

        return [.. project.Items()
            .Where(i => label is null || Same(d.Label(i), label))
            .Where(i => status is null || Same(d.Status(i), status))
            .Where(i => keyword is null || d.KeywordsOf(i).Any(k => Same(k, keyword)))
            .Where(i => customField is null || (d.CustomMetadataOf(i).TryGetValue(customField.Trim(), out var value)
                && (customValue is null || Same(value, customValue))))
            .Select(i => Describe(project, i))];
    });

    [McpServerTool(Name = "export_outline", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Outline as a table: structure, synopses, labels, statuses, keywords, custom fields and word counts.")]
    public string ExportOutline(
        [Description("markdown or csv")] string format = "markdown",
        [Description("draft (default), research, all, or the UUID, title or path of a folder")] string scope = "draft",
        [Description("Page number of the result, from 1")] int page = 1) => session.Use(project =>
    {
        var csv = format.Trim().ToUpperInvariant() switch
        {
            "CSV" => true,
            "MARKDOWN" => false,
            _ => throw new ScrivenerException("Parameter format: markdown or csv."),
        };
        var d = project.Definitions;
        var rows = new List<string[]>
        {
            (string[])["Path", "Type", "Words", "Label", "Status", "Keywords", "In compile", .. d.CustomFields.Select(f => f.Title), "Synopsis"],
        };
        foreach (var item in ReadingTools.InScope(project, scope))
        {
            var custom = d.CustomFields.Select(f => item.CustomMetadata.TryGetValue(f.Id, out var raw) ? f.Display(raw) : "");
            rows.Add(
            [
                item.Path, item.Type, $"{project.CountWords(item)}", d.Label(item) ?? "", d.Status(item) ?? "",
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

        return Paging.Page(text.ToString().TrimEnd(), page, options.Value.MaxResultChars);
    });

    private static DocumentMetadata Describe(ScrivenerProject project, BinderItem item) => new(
        item.Id, item.Path, item.Type, project.Definitions.Label(item), project.Definitions.Status(item),
        project.Definitions.KeywordsOf(item), project.Definitions.CustomMetadataOf(item), item.IncludeInCompile,
        item.Created, item.Modified, project.ReadSynopsis(item));

    private static void Known(string? value, IEnumerable<string> names, string kind)
    {
        var available = names.ToList();
        if (value is not null && !available.Exists(n => Same(n, value)))
        {
            throw new ScrivenerException($"There is no {kind} “{value}”. Available: {string.Join(", ", available)}.");
        }
    }

    private static bool Same(string? a, string b) => string.Equals(a?.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);
}

public sealed record DocumentMetadata(
    string Id,
    string Path,
    string Type,
    string? Label,
    string? Status,
    IReadOnlyList<string> Keywords,
    IReadOnlyDictionary<string, string> CustomMetadata,
    bool IncludeInCompile,
    string? Created,
    string? Modified,
    string Synopsis);

public sealed record CustomField(string Title, string Type, IReadOnlyList<string> Options);

public sealed record MetadataDefinitions(
    IReadOnlyList<string> Labels, IReadOnlyList<string> Statuses, IReadOnlyList<string> Keywords, IReadOnlyList<CustomField> CustomFields);
