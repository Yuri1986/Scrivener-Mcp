namespace Scrivener.Core.Model;

/// <summary>Wartości atrybutu <c>Type</c> elementu bindera (docs/FORMAT.md, 2.1). Inne typy są dozwolone.</summary>
public static class BinderItemTypes
{
    public const string Draft = "DraftFolder";
    public const string Research = "ResearchFolder";
    public const string Trash = "TrashFolder";
    public const string Folder = "Folder";
    public const string Text = "Text";
}

/// <summary>Element bindera. Kolejność <see cref="Children"/> to kolejność w Scrivenerze.</summary>
public sealed class BinderItem
{
    private readonly List<BinderItem> children = [];

    public required string Id { get; init; }

    public required string Type { get; init; }

    public required string Title { get; init; }

    public string? Created { get; init; }

    public string? Modified { get; init; }

    /// <summary>Brak elementu w .scrivx oznacza „nie”.</summary>
    public bool IncludeInCompile { get; init; }

    public string? LabelId { get; init; }

    public string? StatusId { get; init; }

    public IReadOnlyList<string> KeywordIds { get; init; } = [];

    /// <summary>Surowe wartości własnych metadanych: ID pola → wartość z pliku.</summary>
    public IReadOnlyDictionary<string, string> CustomMetadata { get; init; } = new Dictionary<string, string>();

    public BinderItem? Parent { get; private set; }

    public IReadOnlyList<BinderItem> Children => children;

    /// <summary>Element najwyższego poziomu, w którym leży ten element.</summary>
    public BinderItem Root => Parent?.Root ?? this;

    /// <summary>Czy element należy do manuskryptu. Decyduje typ korzenia, nigdy tytuł.</summary>
    public bool IsInDraft => Root.Type == BinderItemTypes.Draft;

    /// <summary>Whether the content is text; <c>false</c> for imported files such as Image or PDF.</summary>
    public bool HasReadableText =>
        Type is BinderItemTypes.Text or BinderItemTypes.Folder or BinderItemTypes.Draft or BinderItemTypes.Research or BinderItemTypes.Trash;

    public bool IsInTrash => Root.Type == BinderItemTypes.Trash;

    public string Path => Parent is null ? Title : Parent.Path + "/" + Title;

    public IEnumerable<BinderItem> SelfAndDescendants() =>
        children.SelectMany(c => c.SelfAndDescendants()).Prepend(this);

    internal void Add(BinderItem child)
    {
        child.Parent = this;
        children.Add(child);
    }
}
