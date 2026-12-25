using System.Text.RegularExpressions;

using Scrivener.Core.Text.Abstractions;
using Scrivener.Core.Text.Models;

namespace Scrivener.Core.Text.Services;

/// <summary>
/// The <c>scrivener:</c> block in an article's front matter. Editing works on the text, so other fields, comments and the layout stay unchanged.
/// </summary>
public sealed partial class FrontMatter : IFrontMatter
{
    /// <summary>The front matter at the start of the text; its length is 0 when the text does not start with one.</summary>
    public FrontMatterBlock Find(string text)
    {
        var match = Pattern().Match(text);
        return new FrontMatterBlock(match.Length, match.Groups["yaml"].Value);
    }

    /// <summary>Removes the <c>scrivener:</c> block, or the whole front matter if there is nothing else in it.</summary>
    public string RemoveLink(string text)
    {
        var match = Pattern().Match(text);
        if (!match.Success || LinkBlock().Match(match.Groups["yaml"].Value) is not { Success: true } block)
        {
            return text;
        }

        var yaml = match.Groups["yaml"];
        return block.Length == yaml.Length ? text[match.Length..] : text.Remove(yaml.Index + block.Index, block.Length);
    }

    /// <summary>Inserts or replaces the <c>scrivener:</c> block.</summary>
    /// <param name="text">The whole article.</param>
    /// <param name="frontMatter">Whether the article has front matter.</param>
    /// <param name="fields">Fields of the block, already written as YAML.</param>
    public string SetLink(string text, FrontMatterPresence frontMatter, IEnumerable<YamlField> fields)
    {
        var newLine = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var block = $"scrivener:{newLine}{string.Concat(fields.Select(f => $"  {f.Name}: {f.Value}{newLine}"))}";
        if (frontMatter == FrontMatterPresence.Absent)
        {
            return $"---{newLine}{block}---{newLine}{text}";
        }

        var yaml = Pattern().Match(text).Groups["yaml"];
        return LinkBlock().Match(yaml.Value) is { Success: true } old
            ? text.Remove(yaml.Index + old.Index, old.Length).Insert(yaml.Index + old.Index, block)
            : text.Insert(yaml.Index + yaml.Length, block);
    }

    /// <summary>Replaces, adds or (for <c>null</c>) removes a top-level field. All other lines stay unchanged.</summary>
    /// <param name="text">The whole article.</param>
    /// <param name="frontMatter">Whether the article has front matter.</param>
    /// <param name="name">Field name.</param>
    /// <param name="lines">YAML lines including the field name.</param>
    public string SetField(string text, FrontMatterPresence frontMatter, string name, IReadOnlyList<string>? lines)
    {
        var newLine = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var field = string.Concat((lines ?? []).Select(l => l + newLine));
        if (frontMatter == FrontMatterPresence.Absent)
        {
            return field.Length == 0 ? text : $"---{newLine}{field}---{newLine}{text}";
        }

        var yaml = Pattern().Match(text).Groups["yaml"];
        // A list may have no indentation, and a multi-line text may contain empty lines.
        var old = Regex.Match(yaml.Value, $@"^{Regex.Escape(name)}[ \t]*:[^\n]*\n(?:(?:[ \t]+|-[ \t])[^\n]*\n|[ \t]*\r?\n(?=[ \t]+\S))*", RegexOptions.Multiline);
        if (old.Success)
        {
            return text.Remove(yaml.Index + old.Index, old.Length).Insert(yaml.Index + old.Index, field);
        }

        var link = LinkBlock().Match(yaml.Value);
        return text.Insert(yaml.Index + (link.Success ? link.Index : yaml.Length), field);
    }

    [GeneratedRegex(@"\A---[ \t]*\r?\n(?<yaml>(?:.*?\n)??)(?:---|\.\.\.)[ \t]*(?:\r?\n|\z)", RegexOptions.Singleline)]
    private static partial Regex Pattern();

    [GeneratedRegex(@"^scrivener:[^\n]*\n(?:[ \t]+[^\n]*\n)*", RegexOptions.Multiline)]
    private static partial Regex LinkBlock();
}