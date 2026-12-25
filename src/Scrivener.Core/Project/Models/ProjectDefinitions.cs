namespace Scrivener.Core.Project.Models;

public sealed record ProjectDefinitions(
    IReadOnlyList<NamedDefinition> Labels,
    IReadOnlyList<NamedDefinition> Statuses,
    IReadOnlyList<NamedDefinition> Keywords,
    IReadOnlyList<CustomFieldDefinition> CustomFields)
{
    /// <summary>ID that means no label or no status.</summary>
    public const string NoneId = "-1";

    /// <summary>Title of the custom field with the path of the linked wiki article.</summary>
    public const string WikiPathTitle = "WikiPath";

    /// <summary>Path of the linked wiki article; <c>null</c> when the document is not linked.</summary>
    public string? WikiPath(BinderItem item) =>
        CustomFields.Where(f => f.Title == WikiPathTitle).Select(f => item.CustomMetadata.GetValueOrDefault(f.Id)).FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));

    public string? Label(BinderItem item) => Lookup(Labels, item.LabelId);

    public string? Status(BinderItem item) => Lookup(Statuses, item.StatusId);

    public IReadOnlyList<string> KeywordsOf(BinderItem item) =>
        [.. item.KeywordIds.Select(id => Lookup(Keywords, id) ?? $"(unknown keyword {id})")];

    public IReadOnlyDictionary<string, string> CustomMetadataOf(BinderItem item)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (id, raw) in item.CustomMetadata)
        {
            var field = CustomFields.FirstOrDefault(f => f.Id == id);
            // Two fields can have the same title; the key of the second one is then its ID.
            if (!result.TryAdd(field?.Title ?? id, field?.Display(raw) ?? raw))
            {
                result[id] = field?.Display(raw) ?? raw;
            }
        }

        return result;
    }

    private static string? Lookup(IReadOnlyList<NamedDefinition> definitions, string? id) =>
        id is null or NoneId ? null : definitions.FirstOrDefault(d => d.Id == id)?.Title ?? $"(unknown ID {id})";
}