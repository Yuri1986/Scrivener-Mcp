using Scrivener.Core.Rtf.Models;

namespace Scrivener.Core.Writing.Models;

/// <summary>Wiki article to be created in the project.</summary>
/// <param name="DocumentId">UUID of the new document, already written in <paramref name="File"/>.</param>
/// <param name="WikiPath">Article path relative to the wiki directory.</param>
/// <param name="Title">Document title.</param>
/// <param name="Body">Content in Markdown.</param>
/// <param name="Shown">Content in the form the document should show.</param>
/// <param name="Summary">Synopsis.</param>
/// <param name="Tags">Keywords; unknown ones are created in the project.</param>
/// <param name="Parent">Subfolder in the wiki folder.</param>
/// <param name="Base">Article without the <c>scrivener:</c> block.</param>
/// <param name="File">Article file: as read, and with the link written in it.</param>
/// <param name="Images">Images that <paramref name="Shown"/> refers to.</param>
public sealed record ArticleImport(
    string DocumentId, string WikiPath, string Title, string Body, string Shown, string Summary, IReadOnlyList<string> Tags, string? Parent, string Base, ArticleFile File,
    Func<string, RtfImage?>? Images = null);