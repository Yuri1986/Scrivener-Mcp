namespace Scrivener.Core.Text.Models;

/// <summary>The pieces of Markdown syntax that more than one place recognizes, as parts of regular expressions and of addresses.</summary>
public static class MarkdownGrammar
{
    /// <summary>The marker of a list item with the space after it, without the indent before it. The group <c>number</c> holds the number of a numbered item.</summary>
    public const string ListMarker = @"(?:[-*+]|(?<number>[0-9]{1,9})[.)])[ \t]+";

    /// <summary>A heading without its indent: the group <c>marks</c> holds the number signs, the group <c>text</c> the title.</summary>
    public const string Heading = @"(?<marks>#{1,6})[ \t]+(?<text>.+?)(?:[ \t]+#+)?";

    /// <summary>Start of the address of a link to a Scrivener document; its UUID follows.</summary>
    public const string DocumentScheme = "scrivlnk://";

    /// <summary>Start of the address the server gives to an image whose file it has found; the key of the image follows.</summary>
    public const string ImageScheme = "scrivimg://";
}
