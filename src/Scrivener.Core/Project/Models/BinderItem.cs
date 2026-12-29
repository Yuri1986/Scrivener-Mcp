namespace Scrivener.Core.Project.Models;

/// <summary>Binder item. The order of <see cref="Children"/> is the order in Scrivener.</summary>
public sealed class BinderItem
{
    private readonly List<BinderItem> _children = [];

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

    public IReadOnlyList<BinderItem> Children => _children;

    /// <summary>The top-level item that contains this item.</summary>
    public BinderItem Root => Parent?.Root ?? this;

    /// <summary>
    /// Whether the item belongs to the manuscript. The type decides, never the title: the item or anything above it is a Draft folder.
    /// Scrivener keeps that folder at the top level; one found deeper, in a damaged binder, protects what is in it just the same.
    /// </summary>
    public bool IsInDraft => Type == BinderItemTypes.Draft || Parent is { IsInDraft: true };

    /// <summary>Whether the content is text; <c>false</c> for imported files such as Image or PDF.</summary>
    public bool HasReadableText =>
        Type is BinderItemTypes.Text or BinderItemTypes.Folder or BinderItemTypes.Draft or BinderItemTypes.Research or BinderItemTypes.Trash;

    public bool IsInTrash => Root.Type == BinderItemTypes.Trash;

    public string Path => Parent is null ? Title : Parent.Path + "/" + Title;

    /// <summary>Path of one of the document's files, as a change names it: relative to the project directory, with <c>/</c>.</summary>
    public string DataFile(string name) => new DocumentFile(Id, name).Path;

    /// <summary>Whether the item is, or lies in, the ordinary top-level folder with this title. Draft, Research and Trash have other types.</summary>
    public bool IsInFolder(string title) => Root.Type == BinderItemTypes.Folder && Root.Title == title;

    public IEnumerable<BinderItem> SelfAndDescendants() =>
        _children.SelectMany(c => c.SelfAndDescendants()).Prepend(this);

    internal void Add(BinderItem child)
    {
        child.Parent = this;
        _children.Add(child);
    }
}