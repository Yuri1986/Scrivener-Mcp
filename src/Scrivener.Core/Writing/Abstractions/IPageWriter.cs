using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Rtf.Models;
using Scrivener.Core.Writing.Models;
using Scrivener.Core.Writing.Services;

namespace Scrivener.Core.Writing.Abstractions;

/// <summary>Plans the files and binder entries of a document the server creates or rewrites.</summary>
public interface IPageWriter
{
    /// <summary>Adds a document and the missing folders above it. Returns the titles of the created folders.</summary>
    List<string> AddPage(
        ScrivenerProject project, ChangePlan plan, string rootTitle, BinderItem? folder, string? newFolder, string id, string name, string body,
        Action<ScrivxEditor> edit, Func<string, RtfImage?>? images = null);

    /// <summary>Plans the content of a document from Markdown.</summary>
    void WritePage(ScrivenerProject project, ChangePlan plan, string id, string content, byte[]? headerSource, Func<string, RtfImage?>? images = null);

    /// <summary>Place of a new document in the server's folder. Refuses when the title already exists there.</summary>
    PagePlace Place(ScrivenerProject project, string rootTitle, string? reference, string name);

    string PathOf(string rootTitle, BinderItem? folder, string? newFolder, string name);

    string NewId();

    /// <summary>The Markdown the server will read from a document written from <paramref name="markdown"/>.</summary>
    string Rendered(ScrivenerProject project, string markdown);

    /// <summary>File from which a new page takes its font and page.</summary>
    byte[]? Template(ScrivenerProject project, ChangePlan plan);
}