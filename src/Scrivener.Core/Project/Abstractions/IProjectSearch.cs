using Scrivener.Core.Project.Services;
using Scrivener.Core.Text.Models;

namespace Scrivener.Core.Project.Abstractions;

/// <summary>Searches titles, content, synopses, notes, comments and footnotes.</summary>
public interface IProjectSearch
{
    /// <summary>The paragraphs with a literal text, with their location.</summary>
    /// <param name="project">Project.</param>
    /// <param name="query">Text to search for.</param>
    /// <param name="scope">Where to search; see <see cref="ScrivenerProject.ItemsIn"/>.</param>
    /// <param name="comparison">How letters are compared.</param>
    /// <param name="contextParagraphs">How many paragraphs to show before and after a match.</param>
    string Paragraphs(ScrivenerProject project, string query, string? scope, StringComparison comparison, int contextParagraphs);

    /// <summary>The sentences with a term, covering its inflected endings.</summary>
    string Mentions(ScrivenerProject project, string term, string? scope, MentionOptions options);
}