using Scrivener.Core.Rtf.Models;

namespace Scrivener.Core.Writing.Models;

/// <summary>A document the server is about to create in one of its folders.</summary>
/// <param name="RootTitle">Title of the server's top-level folder.</param>
/// <param name="Place">Where in that folder the document goes.</param>
/// <param name="Id">UUID of the new document.</param>
/// <param name="Name">Title of the new document.</param>
/// <param name="Body">Content in Markdown; empty leaves the document without a content file.</param>
/// <param name="Images">Images that <paramref name="Body"/> refers to.</param>
public sealed record NewPage(string RootTitle, PagePlace Place, string Id, string Name, string Body, Func<string, RtfImage?>? Images = null)
{
    /// <summary>The binder path the document will have.</summary>
    public string Path => string.Join('/', new[] { Place.Folder?.Path ?? RootTitle, Place.NewFolder, Name }.OfType<string>());
}