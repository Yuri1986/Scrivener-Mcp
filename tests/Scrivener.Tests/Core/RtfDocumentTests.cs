using System.Text;

using Scrivener.Core.Rtf.Models;
using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Core;

public class RtfDocumentTests
{
    private const string Header = @"{\rtf1\ansi\ansicpg1252\uc1\deff0{\fonttbl{\f0\fcharset238 A;}{\f1\fcharset0 B;}}{\colortbl;\red0\green0\blue0;}";

    private static RtfDocument Parse(string body) => TestParts.Rtf.Read(Encoding.Latin1.GetBytes(Header + body + "}"));

    [Theory]
    [InlineData(@"\u347\'9Cwieca", "świeca")]
    [InlineData(@"\u55357\'3F\u56898\'3F!", "🙂!")]
    [InlineData(@"\u-10179\'3F\u-8638\'3F", "🙂")]
    [InlineData(@"\uc2\u347\'9C\'9Cx", "śx")]
    [InlineData(@"{\uc0\u347}x", "śx")]
    [InlineData(@"\f0 \'9C", "ś")]
    [InlineData(@"\f1 \'E9", "é")]
    [InlineData(@"a \hich\f0 \emdash \loch\f0  b", "a — b")]
    [InlineData(@"\{a\\b\}", @"{a\b}")]
    [InlineData("a\nb", "ab")]
    [InlineData(@"{\*\unknown secret}visible", "visible")]
    [InlineData(@"a{ }\par b\tab c", "a\nb\tc")]
    public void Parse_DecodesText(string body, string expected) => Assert.Equal(expected, Parse(body).PlainText);

    /// <summary>A document from Scrivener 3.1.6 with a heading, lists and a quote.</summary>
    [Fact]
    public void ToMarkdown_ReadsHeadingsAndListsFromScrivener()
    {
        var document = TestParts.Rtf.Read(File.ReadAllBytes(Path.Combine(TestProject.FixturesDirectory, "style", "content.rtf")));

        Assert.Equal(
            """
            # Świt na przystani

            Borys rozłożył na pomoście wszystko, co zabrał z domu.

            - latarnia z żółtym szkłem
            - zwój liny

            Plan był prosty i miał dwa kroki.

            1. odcumować łódź
            2. płynąć w stronę świateł

            Kto płynie nocą, ten słyszy własne myśli.

            Ala uśmiechnęła się i schowała mapę.
            """.ReplaceLineEndings("\n"),
            document.ToMarkdown());
        Assert.Contains("domu.\nlatarnia", document.PlainText, StringComparison.Ordinal);
    }

    /// <summary>A quote is recognized only through content.styles and the project's styles.xml.</summary>
    [Fact]
    public void ToMarkdown_ReadsBlockQuoteThroughProjectStyles()
    {
        var directory = Path.Combine(TestProject.FixturesDirectory, "style");
        var ids = StyleSheet.ParseIds(File.ReadAllBytes(Path.Combine(directory, "content.styles")));
        using var files = new TestProject();
        var styles = files.Open().Styles;

        var markdown = TestParts.Rtf.Read(File.ReadAllBytes(Path.Combine(directory, "content.rtf")), styles.Resolver(ids)).ToMarkdown();

        Assert.Contains("\n\n> Kto płynie nocą, ten słyszy własne myśli.\n\nAla", markdown, StringComparison.Ordinal);
        Assert.Equal("> a\n>\n> b\n\nc", TestParts.Rtf.Read(
            Encoding.Latin1.GetBytes(Header + @"<$Scr_Ps::0>a\par b<!$Scr_Ps::0>\par c}"), _ => StyleRole.Quote).ToMarkdown());
    }

    /// <summary>Files saved by Scrivener: a style opened at the end of the previous paragraph, a table, an image and both code styles.</summary>
    [Theory]
    [InlineData("article", "# Nagłówek\n\n> [!note] Callout\n>\n> Treść calloutu ^blok-1\n\n%% komentarz")]
    [InlineData("elements", " – `tym` – w swoim środku.\n\n```\nPierwsze zdanie Code Block.\n\nDrugie zdanie Code Block.\n```\n\n| Sprawdzenie jeden | Sprawdzenie **bold** dwa |\n| --- | --- |\n| Sprawdzenie trzy | Sprawdzenie cztery |\n\n![image]\n\nZwykłe zdanie")]
    public void ToMarkdown_ReadsFilesSavedByScrivener(string name, string expected)
    {
        var directory = Path.Combine(TestProject.FixturesDirectory, "style", "saved");
        using var files = new TestProject();
        var ids = StyleSheet.ParseIds(File.ReadAllBytes(Path.Combine(directory, name + ".styles")));

        var markdown = TestParts.Rtf.Read(File.ReadAllBytes(Path.Combine(directory, name + ".rtf")), files.Open().Styles.Resolver(ids)).ToMarkdown();

        Assert.Contains(expected, markdown, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(StyleRole.Quote, "before\n\n> a\n>\n> b\n\nafter")]
    [InlineData(StyleRole.Code, "before\n\n```\na\nb\n```\n\nafter")]
    public void StyleOpenedAtTheEndOfParagraph_BelongsToTheNextOne(StyleRole role, string expected) =>
        Assert.Equal(expected, TestParts.Rtf.Read(
            Encoding.Latin1.GetBytes(Header + @"before<$Scr_Ps::0>\par a\par b<!$Scr_Ps::0>\par after}"), _ => role).ToMarkdown());

    [Fact]
    public void ToMarkdown_KeepsSpacesOutsideEmphasisAndMergesRuns() =>
        Assert.Equal("a **bc** *d* e", Parse(@"{a }{\b1 b}{\b1 c }{\i1 d}{ e}").ToMarkdown());

    [Fact]
    public void Annotation_SplitBetweenGroupsAndParagraphs_IsRecognized()
    {
        var document = Parse(@"{x \{\\Scrv_annot \\color=\{\\R=0.6\\G=0.1\\B=0.0\} \\te}{xt=one\par two}{ \\end_Scrv_annot\}} y");

        Assert.Equal("x one\ntwo y", document.PlainText);
        Assert.Equal("x [Annotation: one]\n\n[Annotation: two] y", document.ToMarkdown());
    }

    [Theory]
    [InlineData("plain text")]
    [InlineData(@"{\rtf1 truncated ż")]
    public void Parse_BrokenFile_Throws(string content) =>
        Assert.Throws<InvalidDataException>(() => TestParts.Rtf.Read(Encoding.UTF8.GetBytes(content)));
}