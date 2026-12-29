using System.ComponentModel;
using System.Text;

using Microsoft.Extensions.Options;

using ModelContextProtocol.Server;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Common.Models;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Mcp.Hosting.Abstractions;
using Scrivener.Mcp.Hosting.Services;
using Scrivener.Mcp.Tools.Models;


namespace Scrivener.Mcp.Tools.Services;

/// <summary>Labels, statuses, keywords, custom fields and the outline.</summary>
[McpServerToolType]
public sealed class MetadataTools
{
    private readonly ProjectSession _session;
    private readonly IOptions<ServerOptions> _options;
    private readonly IPager _pager;

    public MetadataTools(ProjectSession session, IOptions<ServerOptions> options, IPager pager)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(pager);

        _session = session;
        _options = options;
        _pager = pager;
    }

    [McpServerTool(Name = ToolNames.GetMetadata, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Document metadata: label, status, keywords, custom fields, inclusion in compile, dates, synopsis.")]
    public DocumentMetadata GetMetadata([Description("UUID, title or path")] string document) =>
        _session.Use(project => Describe(project, project.Find(document)));

    [McpServerTool(Name = ToolNames.ListMetadataDefinitions, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Labels, statuses, keywords and custom fields defined in the project.")]
    public MetadataDefinitions ListMetadataDefinitions() => _session.Use(project =>
    {
        var d = project.Definitions;
        return new MetadataDefinitions(
            [.. d.Labels.Where(l => l.Id != ProjectDefinitions.NoneId).Select(l => l.Title)],
            [.. d.Statuses.Where(s => s.Id != ProjectDefinitions.NoneId).Select(s => s.Title)],
            [.. d.Keywords.Select(k => k.Title)],
            [.. d.CustomFields.Select(f => new CustomField(f.Title, f.Type, [.. f.Options.Select(o => o.Title)]))]);
    });

    [McpServerTool(Name = ToolNames.QueryByMetadata, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Documents that meet all the given conditions, e.g. all scenes with a given POV label. Without the trash.")]
    public IReadOnlyList<DocumentMetadata> QueryByMetadata(
        [Description("Label name")] string? label = null,
        [Description("Status name")] string? status = null,
        [Description("Keyword")] string? keyword = null,
        [Description("Name of a custom field; without customValue = the field has any value")] string? customField = null,
        [Description("Value of the custom field")] string? customValue = null) => _session.Use<IReadOnlyList<DocumentMetadata>>(project =>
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

    [McpServerTool(Name = ToolNames.ExportOutline, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Outline as a table: structure, synopses, labels, statuses, keywords, custom fields and word counts.")]
    public string ExportOutline(
        [Description("markdown or csv")] string format = "markdown",
        [Description("draft (default), research, all, or the UUID, title or path of a folder")] string scope = "draft",
        [Description("Page number of the result, from 1")] int page = 1) => _session.Use(project =>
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

        return _pager.Page(text.ToString().TrimEnd(), page, _options.Value.MaxResultChars);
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