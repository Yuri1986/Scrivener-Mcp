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

/// <summary>Etykiety, statusy, keywordy, pola własne i konspekt.</summary>
[McpServerToolType]
public sealed class MetadataTools(ProjectSession session, IOptions<ServerOptions> options)
{
    [McpServerTool(Name = "get_metadata", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Metadane dokumentu: etykieta, status, keywordy, pola własne, udział w kompilacji, daty, synopsa.")]
    public DocumentMetadata GetMetadata([Description("UUID, tytuł albo ścieżka")] string document) =>
        session.Use(project => Describe(project, project.Find(document)));

    [McpServerTool(Name = "list_metadata_definitions", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Etykiety, statusy, keywordy i pola własne zdefiniowane w projekcie.")]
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
    [Description("Dokumenty spełniające wszystkie podane warunki, np. wszystkie sceny z daną etykietą POV. Bez kosza.")]
    public IReadOnlyList<DocumentMetadata> QueryByMetadata(
        [Description("Nazwa etykiety")] string? label = null,
        [Description("Nazwa statusu")] string? status = null,
        [Description("Keyword")] string? keyword = null,
        [Description("Nazwa pola własnego; bez customValue = pole ma jakąkolwiek wartość")] string? customField = null,
        [Description("Wartość pola własnego")] string? customValue = null) => session.Use<IReadOnlyList<DocumentMetadata>>(project =>
    {
        if (label is null && status is null && keyword is null && customField is null)
        {
            throw new ScrivenerException("Podaj co najmniej jeden warunek: label, status, keyword albo customField.");
        }

        var d = project.Definitions;
        // Literówka w nazwie ma być błędem, a nie pustym wynikiem.
        Known(label, d.Labels.Select(x => x.Title), "etykiety");
        Known(status, d.Statuses.Select(x => x.Title), "statusu");
        Known(keyword, d.Keywords.Select(x => x.Title), "keywordu");
        Known(customField, d.CustomFields.Select(x => x.Title), "pola własnego");

        return [.. project.Items()
            .Where(i => label is null || Same(d.Label(i), label))
            .Where(i => status is null || Same(d.Status(i), status))
            .Where(i => keyword is null || d.KeywordsOf(i).Any(k => Same(k, keyword)))
            .Where(i => customField is null || (d.CustomMetadataOf(i).TryGetValue(customField.Trim(), out var value)
                && (customValue is null || Same(value, customValue))))
            .Select(i => Describe(project, i))];
    });

    [McpServerTool(Name = "export_outline", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Konspekt jako tabela: struktura, synopsy, etykiety, statusy, keywordy, pola własne i liczby słów.")]
    public string ExportOutline(
        [Description("markdown albo csv")] string format = "markdown",
        [Description("draft (domyślnie), research, all albo UUID, tytuł lub ścieżka folderu")] string scope = "draft",
        [Description("Numer strony wyniku, od 1")] int page = 1) => session.Use(project =>
    {
        var csv = format.Trim().ToUpperInvariant() switch
        {
            "CSV" => true,
            "MARKDOWN" => false,
            _ => throw new ScrivenerException("Parametr format: markdown albo csv."),
        };
        var d = project.Definitions;
        var rows = new List<string[]>
        {
            (string[])["Ścieżka", "Typ", "Słowa", "Etykieta", "Status", "Keywordy", "W kompilacji", .. d.CustomFields.Select(f => f.Title), "Synopsa"],
        };
        foreach (var item in ReadingTools.InScope(project, scope))
        {
            var custom = d.CustomFields.Select(f => item.CustomMetadata.TryGetValue(f.Id, out var raw) ? f.Display(raw) : "");
            rows.Add(
            [
                item.Path, item.Type, $"{project.CountWords(item)}", d.Label(item) ?? "", d.Status(item) ?? "",
                string.Join("; ", d.KeywordsOf(item)), item.IncludeInCompile ? "tak" : "nie", .. custom, project.ReadSynopsis(item),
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
            throw new ScrivenerException($"Nie ma {kind} „{value}”. Dostępne: {string.Join(", ", available)}.");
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
