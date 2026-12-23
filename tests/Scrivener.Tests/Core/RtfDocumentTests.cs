using System.Text;
using Scrivener.Core.Rtf;
using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Core;

public class RtfDocumentTests
{
    private const string Header = @"{\rtf1\ansi\ansicpg1252\uc1\deff0{\fonttbl{\f0\fcharset238 A;}{\f1\fcharset0 B;}}{\colortbl;\red0\green0\blue0;}";

    private static RtfDocument Parse(string body) => RtfDocument.Parse(Encoding.Latin1.GetBytes(Header + body + "}"));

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
    [InlineData(@"{\*\nieznane tajne}widoczne", "widoczne")]
    [InlineData(@"a{ }\par b\tab c", "a\nb\tc")]
    public void Parse_DecodesText(string body, string expected) => Assert.Equal(expected, Parse(body).PlainText);

    /// <summary>Dokument ze Scrivenera 3.1.6 z nagłówkiem, listami i cytatem.</summary>
    [Fact]
    public void ToMarkdown_ReadsHeadingsAndListsFromScrivener()
    {
        var document = RtfDocument.Parse(File.ReadAllBytes(Path.Combine(TestProject.FixturesDirectory, "style", "content.rtf")));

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

    /// <summary>Cytat rozpoznajemy dopiero przez content.styles i styles.xml projektu.</summary>
    [Fact]
    public void ToMarkdown_ReadsBlockQuoteThroughProjectStyles()
    {
        var directory = Path.Combine(TestProject.FixturesDirectory, "style");
        var ids = StyleSheet.ParseIds(File.ReadAllBytes(Path.Combine(directory, "content.styles")));
        using var files = new TestProject();
        var styles = files.Open().Styles;

        var markdown = RtfDocument.Parse(File.ReadAllBytes(Path.Combine(directory, "content.rtf")), styles.Resolver(ids)).ToMarkdown();

        Assert.Contains("\n\n> Kto płynie nocą, ten słyszy własne myśli.\n\nAla", markdown, StringComparison.Ordinal);
        Assert.Equal("> a\n>\n> b\n\nc", RtfDocument.Parse(
            Encoding.Latin1.GetBytes(Header + @"<$Scr_Ps::0>a\par b<!$Scr_Ps::0>\par c}"), _ => ParagraphStyle.Quote).ToMarkdown());
    }

    [Fact]
    public void ToMarkdown_KeepsSpacesOutsideEmphasisAndMergesRuns() =>
        Assert.Equal("a **bc** *d* e", Parse(@"{a }{\b1 b}{\b1 c }{\i1 d}{ e}").ToMarkdown());

    [Fact]
    public void Annotation_SplitBetweenGroupsAndParagraphs_IsRecognized()
    {
        var document = Parse(@"{x \{\\Scrv_annot \\color=\{\\R=0.6\\G=0.1\\B=0.0\} \\te}{xt=jeden\par dwa}{ \\end_Scrv_annot\}} y");

        Assert.Equal("x jeden\ndwa y", document.PlainText);
        Assert.Equal("x [Adnotacja: jeden]\n\n[Adnotacja: dwa] y", document.ToMarkdown());
    }

    [Theory]
    [InlineData("zwykły tekst")]
    [InlineData(@"{\rtf1 ucięty")]
    public void Parse_BrokenFile_Throws(string content) =>
        Assert.Throws<InvalidDataException>(() => RtfDocument.Parse(Encoding.UTF8.GetBytes(content)));
}
