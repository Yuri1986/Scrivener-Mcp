using Scrivener.Core.Project.Services;
using Scrivener.Core.Rtf.Models;
using Scrivener.Core.Writing.Models;
using Scrivener.Core.Writing.Services;

namespace Scrivener.Core.Writing.Abstractions;

/// <summary>Plans the files and binder entries of a document the server creates or rewrites.</summary>
public interface IPageWriter
{
    /// <summary>Adds a document and the missing folders above it. Returns the titles of the created folders.</summary>
    /// <param name="project">Project.</param>
    /// <param name="plan">The plan the document is added to.</param>
    /// <param name="page">The new document.</param>
    /// <param name="edit">What else to set on the new binder item.</param>
    List<string> AddPage(ScrivenerProject project, ChangePlan plan, NewPage page, Action<ScrivxEditor> edit);

    /// <summary>Plans the content of a document from Markdown. The font and the page come from its present content or, without one, from another document.</summary>
    void WritePage(ScrivenerProject project, ChangePlan plan, string id, string content, Func<string, RtfImage?>? images = null);

    /// <summary>Place of a new document in the server's folder. Refuses when the title already exists there.</summary>
    PagePlace Place(ScrivenerProject project, string rootTitle, string? reference, string name);

    /// <summary>The Markdown the server will read from a document written from <paramref name="markdown"/>.</summary>
    string Rendered(ScrivenerProject project, string markdown);
}