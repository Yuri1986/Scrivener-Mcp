using System.ComponentModel;

using Microsoft.Extensions.Options;

using ModelContextProtocol.Server;

using Scrivener.Core.Common.Models;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.Project.Abstractions;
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
    private readonly MetadataQuery _query;
    private readonly IOutlineExport _outline;

    public MetadataTools(ProjectSession session, IOptions<ServerOptions> options, IPager pager, MetadataQuery query, IOutlineExport outline)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(pager);
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(outline);

        _session = session;
        _options = options;
        _pager = pager;
        _query = query;
        _outline = outline;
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
            [.. _query.Find(project, new MetadataConditions(label, status, keyword, customField, customValue)).Select(i => Describe(project, i))]);

    [McpServerTool(Name = ToolNames.ExportOutline, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Outline as a table: structure, synopses, labels, statuses, keywords, custom fields and word counts.")]
    public string ExportOutline(
        [Description("markdown or csv")] string format = "markdown",
        [Description("draft (default), research, all, or the UUID, title or path of a folder")] string scope = "draft",
        [Description("Page number of the result, from 1")] int page = 1) => _session.Use(project =>
            _pager.Page(_outline.Export(project, _outline.Format(format), scope).TrimEnd(), page, _options.Value.MaxResultChars));

    private static DocumentMetadata Describe(ScrivenerProject project, BinderItem item) => new(
        item.Id, item.Path, item.Type, project.Definitions.Label(item), project.Definitions.Status(item),
        project.Definitions.KeywordsOf(item), project.Definitions.CustomMetadataOf(item), item.IncludeInCompile,
        item.Created, item.Modified, project.ReadSynopsis(item));
}