namespace Scrivener.Core.Model;

public sealed record NamedDefinition(string Id, string Title);

public sealed record CustomFieldDefinition(string Id, string Title, string Type, IReadOnlyList<NamedDefinition> Options)
{
    /// <summary>Converts the stored form to a readable one: list option → its text, date → <c>yyyy-MM-dd</c>.</summary>
    public string Display(string raw) => Type switch
    {
        "List" => Options.FirstOrDefault(o => o.Id == raw)?.Title ?? raw,
        "Date" when raw.Length >= 10 => raw[..10],
        _ => raw,
    };
}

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
