namespace Scrivener.Core.Project.Models;

/// <summary>Values of the <c>Type</c> attribute of a binder item (docs/FORMAT.md, 2.1). Other types are allowed.</summary>
public static class BinderItemTypes
{
    public const string Draft = "DraftFolder";
    public const string Research = "ResearchFolder";
    public const string Trash = "TrashFolder";
    public const string Folder = "Folder";
    public const string Text = "Text";
}