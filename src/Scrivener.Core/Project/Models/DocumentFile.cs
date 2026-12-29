namespace Scrivener.Core.Project.Models;

/// <summary>One of the files Scrivener keeps for a binder item, in the item's own folder under <c>Files/Data</c> (docs/FORMAT.md).</summary>
/// <param name="DocumentId">UUID of the binder item.</param>
/// <param name="Name">File name, such as <c>content.rtf</c>.</param>
public readonly record struct DocumentFile(string DocumentId, string Name)
{
    /// <summary>The folder of all data folders, as a change names it: relative to the project directory, with <c>/</c> at the end.</summary>
    public const string Root = "Files/Data/";

    /// <summary>The data folder of the item, as a change names it.</summary>
    public string Folder => Root + DocumentId;

    /// <summary>The file, as a change names it: relative to the project directory, with <c>/</c>.</summary>
    public string Path => $"{Folder}/{Name}";
}