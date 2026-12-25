using System.Text.RegularExpressions;

namespace Scrivener.Wiki.Dialects.Services;

internal static partial class MarkdownCode
{
    /// <summary>Replaces code and HTML comments with spaces of the same length: syntax inside them is plain text.</summary>
    public static string Mask(string body) => CodePattern().Replace(body, m => new string(' ', m.Length));

    [GeneratedRegex(
        @"^[ ]{0,3}(?<fence>`{3,}|~{3,})[^\n]*\n(?:.*?^[ ]{0,3}\k<fence>[`~]*[ \t]*\r?$|.*\z)|(?<ticks>(?<!`)`+(?!`)).+?(?<!`)\k<ticks>(?!`)|<!--.*?(?:-->|\z)",
        RegexOptions.Singleline | RegexOptions.Multiline)]
    private static partial Regex CodePattern();
}