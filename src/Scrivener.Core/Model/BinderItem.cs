namespace Scrivener.Core.Model;

/// <summary>Values of the <c>Type</c> attribute of a binder item (docs/FORMAT.md, 2.1). Other types are allowed.</summary>
public static class BinderItemTypes
{
    public const string Draft = "DraftFolder";
    public const string Research = "ResearchFolder";
    public const string Trash = "TrashFolder";
    public const string Folder = "Folder";
    public const string Text = "Text";
}

/// <summary>Binder item. The order of <see cref="Children"/> is the order in Scrivener.</summary>
public sealed class BinderItem
{
    private readonly List<BinderItem> children = [];

    public required string Id { get; init; }

    public required string Type { get; init; }

    public required string Title { get; init; }

    public string? Created { get; init; }

    public string? Modified { get; init; }

    /// <summary>A missing element in .scrivx means "no".</summary>
    public bool IncludeInCompile { get; init; }

    public string? LabelId { get; init; }

    public string? StatusId { get; init; }

    public IReadOnlyList<string> KeywordIds { get; init; } = [];

    /// <summary>Raw custom metadata values: field ID → value from the file.</summary>
    public IReadOnlyDictionary<string, string> CustomMetadata { get; init; } = new Dictionary<string, string>();

    public BinderItem? Parent { get; private set; }

    public IReadOnlyList<BinderItem> Children => children;

    /// <summary>The top-level item that contains this item.</summary>
    public BinderItem Root => Parent?.Root ?? this;

    /// <summary>Whether the item belongs to the manuscript. The type of the root decides, never the title.</summary>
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
