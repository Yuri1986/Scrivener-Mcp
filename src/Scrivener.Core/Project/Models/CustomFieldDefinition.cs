namespace Scrivener.Core.Project.Models;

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