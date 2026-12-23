using System.Text;
using Scrivener.Core.Rtf;
using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Core;

public sealed class MarkdownTests : IDisposable
{
    private readonly TestProject files = new();
    private readonly StyleSheet styles;

    public MarkdownTests() => styles = files.Open().Styles;

    public void Dispose() => files.Dispose();

    private string RoundTrip(string markdown, StyleSheet? sheet = null)
    {
        var (rtf, used) = RtfWriter.FromMarkdown(markdown, null, sheet ?? styles);
        var ids = used is null ? [] : StyleSheet.ParseIds(used);
        return RtfDocument.Parse(rtf, styles.Resolver(ids)).ToMarkdown();
    }

    [Theory]
    [InlineData("Zażółć **gęślą** *jaźń* i ***oba***. 🙂")]
    [InlineData("# Tytuł\n\nAkapit\n\n## Podtytuł z *kursywą*")]
    [InlineData("> cytat **mocny**\n>\n> drugi\n\npo cytacie")]
    [InlineData("- a\n- b\n    - c\n    - d\n- e")]
    [InlineData("3. trzy\n4. cztery\n    1. raz\n    2. dwa\n5. pięć")]
    [InlineData("[strona ż](https://example.com/ąę_(x)) i [scena](scrivlnk://021E7A6D-B6AC-4B12-926C-90E27256A828)")]
    [InlineData("[artykuł](postacie/ala.md), [[Ala|alias]], ![[mapa.png]], ![obraz](https://example.com/a.png)")]
    [InlineData("### Bez stylu w projekcie")]
    [InlineData("| a | b |\n| --- | --- |\n| 1 *x* | `k` \\| ż |")]
    [InlineData("przed\n\n| a |\n| --- |\n\n| b |\n| --- |\n|  |\n\n- po")]
    [InlineData("| a | b |\n\nto nie tabela")]
    [InlineData("**`gruby kod *x*`** i ``a`b``")]
    [InlineData("---")]
    [InlineData("a\n\n```\nkod *x* żółć\n\n    wcięty \\\\ {}\n```\n\nb")]
    [InlineData("> [!note] Uwaga")]
    [InlineData("<div class=\"x\">html</div>")]
    [InlineData("snake_case_nazwa, 2 \\* 3, {nawiasy}, C:\\Pisanie, `kod`")]
    public void SupportedMarkdown_SurvivesRoundTrip(string markdown) => Assert.Equal(markdown, RoundTrip(markdown));

    [Theory]
    [InlineData("jeden\ndwa", "jeden\n\ndwa")]
    [InlineData("__a__ _b_ \\_c\\_", "**a** *b* _c_")]
    [InlineData("**a *b* c** d", "**a** ***b*** **c** d")]
    [InlineData("***a** b*", "***a*** *b*")]
    [InlineData("* a\n\n* b\n  dalej", "- a\n- b dalej")]
    [InlineData("- a\n\n1. b", "- a\n1. b")]
    [InlineData("~~~csharp\n# *nie* nagłówek\n~~~\n# tak", "```\n# *nie* nagłówek\n```\n\n# tak")]
    [InlineData("```\n```", "```\n```")]
    [InlineData("```\nniezamknięty\n", "```\nniezamknięty\n```")]
    [InlineData("````\n```\n````", "````\n```\n````")]
    [InlineData("**niezamknięte i *też", "\\*\\*niezamknięte i \\*też")]
    public void Markdown_IsNormalized(string markdown, string expected) => Assert.Equal(expected, RoundTrip(markdown));

    [Fact]
    public void MissingStyles_KeepHeadingAndQuoteAsText() => Assert.Equal("# Tytuł\n\n> cytat", RoundTrip("# Tytuł\n> cytat", StyleSheet.Empty));

    [Fact]
    public void MissingCodeStyle_KeepsFence() => Assert.Equal("```sql\nkod *x*\n\n  dalej\n```\n\nb", RoundTrip("```sql\nkod *x*\n\n  dalej\n```\nb", StyleSheet.Empty));

    /// <summary>Kluczowe fragmenty muszą wyglądać tak, jak zapisuje je Scrivener (tests/fixtures/style).</summary>
    [Fact]
    public void GeneratedRtf_MatchesScrivenerDialect()
    {
        var directory = Path.Combine(TestProject.FixturesDirectory, "style");
        var original = File.ReadAllBytes(Path.Combine(directory, "content.rtf"));
        var scrivener = Encoding.Latin1.GetString(original);

        // Szablon ma już własne listy, które nie mogą się zdublować.
        var (bytes, used) = RtfWriter.FromMarkdown("# Świt\n- a\n- b\n\nx\n1. c\n2. d\n\n> cytat", original, styles);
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
