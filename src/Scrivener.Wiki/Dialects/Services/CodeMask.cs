using System.Text.RegularExpressions;

using Scrivener.Wiki.Dialects.Abstractions;

namespace Scrivener.Wiki.Dialects.Services;

public sealed partial class CodeMask : ICodeMask
{
    public string Mask(string body) => CodePattern().Replace(body, m => new string(' ', m.Length));

    [GeneratedRegex(
        @"^[ ]{0,3}(?<fence>`{3,}|~{3,})[^\n]*\n(?:.*?^[ ]{0,3}\k<fence>[`~]*[ \t]*\r?$|.*\z)|(?<ticks>(?<!`)`+(?!`)).+?(?<!`)\k<ticks>(?!`)|<!--.*?(?:-->|\z)",
        RegexOptions.Singleline | RegexOptions.Multiline)]
    private static partial Regex CodePattern();
}