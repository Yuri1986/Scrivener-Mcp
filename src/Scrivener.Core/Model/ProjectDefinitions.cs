namespace Scrivener.Core.Model;

public sealed record NamedDefinition(string Id, string Title);

public sealed record CustomFieldDefinition(string Id, string Title, string Type, IReadOnlyList<NamedDefinition> Options)
{
    /// <summary>Zamienia zapis z pliku na postać czytelną: opcja listy → jej tekst, data → <c>yyyy-MM-dd</c>.</summary>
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
    /// <summary>ID oznaczające brak etykiety lub statusu.</summary>
    public const string NoneId = "-1";

    public string? Label(BinderItem item) => Lookup(Labels, item.LabelId);

    public string? Status(BinderItem item) => Lookup(Statuses, item.StatusId);

    public IReadOnlyList<string> KeywordsOf(BinderItem item) =>
        [.. item.KeywordIds.Select(id => Lookup(Keywords, id) ?? $"(nieznany keyword {id})")];

    public IReadOnlyDictionary<string, string> CustomMetadataOf(BinderItem item)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (id, raw) in item.CustomMetadata)
        {
            var field = CustomFields.FirstOrDefault(f => f.Id == id);
            // Dwa pola mogą mieć ten sam tytuł; wtedy kluczem drugiego jest ID.
            if (!result.TryAdd(field?.Title ?? id, field?.Display(raw) ?? raw))
            {
                result[id] = field?.Display(raw) ?? raw;
            }
        }

        return result;
    }

    private static string? Lookup(IReadOnlyList<NamedDefinition> definitions, string? id) =>
        id is null or NoneId ? null : definitions.FirstOrDefault(d => d.Id == id)?.Title ?? $"(nieznane ID {id})";
}
