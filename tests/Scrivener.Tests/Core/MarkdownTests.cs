using System.Text;

using Scrivener.Core.Rtf.Models;
using Scrivener.Core.Rtf.Services;
using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Core;

public sealed class MarkdownTests : IDisposable
{
    private readonly TestProject _files = new();
    private readonly StyleSheet _styles;

    public MarkdownTests() => _styles = _files.Open().Styles;

    public void Dispose() => _files.Dispose();

    private string RoundTrip(string markdown, StyleSheet? sheet = null)
    {
        var (rtf, used) = RtfWriter.FromMarkdown(markdown, null, sheet ?? _styles);
        var ids = used is null ? [] : StyleSheet.ParseIds(used);
        return TestParts.Rtf.Read(rtf, _styles.Resolver(ids)).ToMarkdown();
    }

    [Theory]
    [InlineData("Zażółć **gęślą** *jaźń* and ***oba***. 🙂")]
    [InlineData("# Title ł\n\nParagraph\n\n## Subtitle with *italics*")]
    [InlineData("> quote **strong**\n>\n> second\n\nafter the quote")]
    [InlineData("- a\n- b\n    - c\n    - d\n- e")]
    [InlineData("3. three\n4. four\n    1. one\n    2. two\n5. five ęć")]
    [InlineData("[page ż](https://example.com/ąę_(x)) and [scene](scrivlnk://021E7A6D-B6AC-4B12-926C-90E27256A828)")]
    [InlineData("[article ł](characters/ala.md), [[Ala|alias]], ![[map.png]], ![picture](https://example.com/a.png)")]
    [InlineData("### No style in the project")]
    [InlineData("| a | b |\n| --- | --- |\n| 1 *x* | `k` \\| ż |")]
    [InlineData("before\n\n| a |\n| --- |\n\n| b |\n| --- |\n|  |\n\n- after")]
    [InlineData("| a | b |\n\nnot a table")]
    [InlineData("**`bold code *x*`** and ``a`b``")]
    [InlineData("---")]
    [InlineData("a\n\n```\ncode *x* żółć\n\n    indented \\\\ {}\n```\n\nb")]
    [InlineData("> [!note] Warning")]
    [InlineData("<div class=\"x\">html</div>")]
    [InlineData("snake_case_name, 2 \\* 3, {braces}, C:\\Writing, `code`")]
    public void SupportedMarkdown_SurvivesRoundTrip(string markdown) => Assert.Equal(markdown, RoundTrip(markdown));

    [Theory]
    [InlineData("one\ntwo", "one\n\ntwo")]
    [InlineData("__a__ _b_ \\_c\\_", "**a** *b* _c_")]
    [InlineData("**a *b* c** d", "**a** ***b*** **c** d")]
    [InlineData("***a** b*", "***a*** *b*")]
    [InlineData("* a\n\n* b\n  more", "- a\n- b more")]
    [InlineData("- a\n\n1. b", "- a\n1. b")]
    [InlineData("~~~csharp\n# *not* a heading\n~~~\n# yes", "```\n# *not* a heading\n```\n\n# yes")]
    [InlineData("```\n```", "```\n```")]
    [InlineData("```\nunclosed\n", "```\nunclosed\n```")]
    [InlineData("````\n```\n````", "````\n```\n````")]
    [InlineData("**unclosed and *also", "\\*\\*unclosed and \\*also")]
    public void Markdown_IsNormalized(string markdown, string expected) => Assert.Equal(expected, RoundTrip(markdown));

    [Fact]
    public void MissingStyles_KeepHeadingAndQuoteAsText() => Assert.Equal("# Title ł\n\n> quote", RoundTrip("# Title ł\n> quote", StyleSheet.Empty));

    [Fact]
    public void MissingCodeStyle_KeepsFence() => Assert.Equal("```sql\ncode *x*\n\n  more\n```\n\nb", RoundTrip("```sql\ncode *x*\n\n  more\n```\nb", StyleSheet.Empty));

    /// <summary>The key fragments must look the way Scrivener writes them (tests/fixtures/style).</summary>
    [Fact]
    public void GeneratedRtf_MatchesScrivenerDialect()
    {
        var directory = Path.Combine(TestProject.FixturesDirectory, "style");
        var original = File.ReadAllBytes(Path.Combine(directory, "content.rtf"));
        var scrivener = Encoding.Latin1.GetString(original);

        // The template already has its own lists, which must not be duplicated.
        var (bytes, used) = RtfWriter.FromMarkdown("# Dawn Ś\n- a\n- b\n\nx\n1. c\n2. d\n\n> quote", original, _styles);
        var rtf = Encoding.Latin1.GetString(bytes);

        Assert.Equal(File.ReadAllText(Path.Combine(directory, "content.styles")), Encoding.ASCII.GetString(used!));
        Assert.DoesNotContain(bytes, b => b > 127);
        foreach (var part in new[]
        {
            Between(scrivener, "{\\*\\listtable", "\\paperw"),
            Between(scrivener, "{\\rtf1", "{\\*\\listtable"),
            @"\sb260\sl262\slmult1\ltrch\loch {",
            @"{\listtext" + "\t" + @"\f0\fs24\b0\i0 \uc0\u8226 " + "\t}",
            "\\par\\plain \\ilvl0{\\listtext\t\\f0\\fs24\\b0\\i0 2.\t}",
            @"\fs36\b1\i0 <$Scr_Ps::0><$Scr_H::1>",
            "<$Scr_Ps::1>",
        })
        {
            Assert.Contains(part, scrivener, StringComparison.Ordinal);
            Assert.Contains(part, rtf, StringComparison.Ordinal);
        }

        static string Between(string text, string from, string to)
        {
            var start = text.IndexOf(from, StringComparison.Ordinal);
            return text[start..text.IndexOf(to, start, StringComparison.Ordinal)];
        }
    }
}