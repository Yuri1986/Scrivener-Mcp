using Scrivener.Core.Text.Models;

namespace Scrivener.Core.Text.Abstractions;

/// <summary>
/// The <c>scrivener:</c> block in an article's front matter. Editing works on the text, so other fields, comments and the layout stay unchanged.
/// </summary>
public interface IFrontMatter
{
    /// <summary>The front matter at the start of the text; its length is 0 when the text does not start with one.</summary>
    FrontMatterBlock Find(string text);

    /// <summary>Removes the <c>scrivener:</c> block, or the whole front matter if there is nothing else in it.</summary>
    string RemoveLink(string text);

    string SetLink(string text, FrontMatterPresence frontMatter, IEnumerable<YamlField> fields);

    string SetField(string text, FrontMatterPresence frontMatter, string name, IReadOnlyList<string>? lines);
}