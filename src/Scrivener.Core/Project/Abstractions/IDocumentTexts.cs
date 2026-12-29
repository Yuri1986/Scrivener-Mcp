using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;

namespace Scrivener.Core.Project.Abstractions;

/// <summary>The text of documents the way a reader gets it: as Markdown, with word counts.</summary>
public interface IDocumentTexts
{
    /// <summary>One document as Markdown, with footnotes and comments.</summary>
    string Document(ScrivenerProject project, BinderItem item, DocumentParts parts);

    /// <summary>A folder with all its documents, in binder order.</summary>
    string Folder(ScrivenerProject project, BinderItem folder);

    /// <summary>Words of the content, counted like the bar under Scrivener's editor.</summary>
    int CountWords(ScrivenerProject project, BinderItem item);

    /// <summary>Word counts of the documents in a scope, and their total.</summary>
    string WordCounts(ScrivenerProject project, string? scope);
}