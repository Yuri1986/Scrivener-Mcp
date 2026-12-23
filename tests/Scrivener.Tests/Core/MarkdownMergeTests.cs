using Scrivener.Core.Rtf;
using Scrivener.Core.Text;
using Scrivener.Tests.Infrastructure;
using Scrivener.Wiki;

namespace Scrivener.Tests.Core;

public sealed class MarkdownMergeTests : IDisposable
{
    private const string Source =
        "\n# Tytuł #\nPierwszy akapit.\nDrugi wiersz _kursywą_.\n\n\n* gwiazdka\n* druga\n  dalszy ciąg\n  * głęboko\n\n> cytat\n>\n> drugi\n\n```\nkod\n\n  kod 2\n```\n1) raz\n1) dwa\n\nKoniec.";

    private readonly TestProject files = new();
    private readonly StyleSheet styles;

    public MarkdownMergeTests() => styles = files.Open().Styles;

    public void Dispose() => files.Dispose();

    /// <summary>Dokument z treścią <paramref name="edited"/> scalany do <paramref name="source"/>.</summary>
    private string Merge(string source, string edited) =>
        MarkdownMerge.Apply(source, MarkdownMerge.Render(edited, styles), new Dictionary<string, DocumentComment>(), styles);

    [Theory]
    [InlineData("markdown")]
    [InlineData("wikilinks")]
    public void UnchangedArticle_StaysIdentical(string dialect)
    {
        var store = new FileWikiStore(Path.Combine(TestProject.FixturesDirectory, "wiki", dialect));
        Assert.All(store.List().Select(store.Read), a => Assert.Equal(a.Body, Merge(a.Body, a.Body)));
    }

    [Fact]
    public void UnchangedText_StaysIdentical_WithAnyLayout()
    {
        string[] lines =
        [
            "", "", "akapit", "akapit", "# Nagłówek", "### Trzeci", "* punkt", "- punkt", "    - głębiej", "  1. numer", "3) numer", "> cytat", ">",
            "```", "~~~", "---", "| a | b |", "|---|:-:|", "| `x` |", "`kod` w tekście", "<div>", "  wcięty", "**gruby** i _kursywa_", "gwiazdka \\* i * luzem", "[[Ala|link]] ![[osad]]", "- ", "\ttab",
        ];
        var random = new Random(11);
        for (var round = 0; round < 1500; round++)
        {
            var end = random.Next(3) == 0 ? "\r\n" : "\n";
            var source = string.Join(end, Enumerable.Range(0, random.Next(1, 14)).Select(_ => lines[random.Next(lines.Length)]));
            // Pusty dokument nie ma akapitów, więc nie ma czego zachować.
            if (MarkdownMerge.Render(source, styles).ToMarkdown().Length > 0)
            {
                Assert.Equal(source, Merge(source, source));
            }
        }
    }

    [Theory]
    [InlineData("Pierwszy akapit.", "Pierwszy zmieniony akapit.")]
    [InlineData("* druga\n  dalszy ciąg", "* inna")]
    [InlineData("  * głęboko", "  * głębiej")]
    [InlineData("Koniec.", "Koniec **gruby**.")]
    [InlineData("> drugi", "> trzeci")]
    public void ChangedParagraph_LeavesTheRestUntouched(string old, string changed)
    {
        var expected = Source.Replace(old, changed, StringComparison.Ordinal);

        Assert.Equal(expected, Merge(Source, expected));
    }

    [Theory]
    [InlineData("a\n\nb\n", "a\n\nnowy\n\nb", "a\n\nnowy\n\nb\n")]
    [InlineData("a\nb\n", "a\nb\nnowy", "a\nb\n\nnowy\n")]
    [InlineData("* a\n* b\n", "- a\n- nowy\n- b", "* a\n- nowy\n* b\n")]
    [InlineData("a\n\nb\n\nc", "a\n\nc", "a\n\nc")]
    [InlineData("a\n", "", "")]
    [InlineData("", "nowy", "nowy\n")]
    [InlineData("a\r\n\r\nb\r\n", "a\n\nb\n\nc", "a\r\n\r\nb\r\n\r\nc\r\n")]
    public void AddedAndRemovedParagraphs(string source, string edited, string expected) => Assert.Equal(expected, Merge(source, edited));

    /// <summary>Po każdej edycji ponowny import daje dokładnie to, co jest w Scrivenerze.</summary>
    [Fact]
    public void Result_AlwaysRendersAsTheDocument()
    {
        string[] lines = ["akapit", "drugi *kursywą*", "# Nagłówek", "* punkt", "    * głębiej", "1. numer", "> cytat", "[[Ala]]", ""];
        var random = new Random(5);
        for (var round = 0; round < 1500; round++)
        {
            string Text() => string.Join('\n', Enumerable.Range(0, random.Next(1, 10)).Select(_ => lines[random.Next(lines.Length)]));
            var (source, edited) = (Text(), Text());

            Assert.Equal(Plain(edited), Plain(Merge(source, edited)));
        }

        // Numer i wcięcie listy zależą od sąsiadów, więc porównujemy sam tekst z formatowaniem.
        List<string> Plain(string markdown) => [.. MarkdownMerge.Render(markdown, styles).Paragraphs
            .Select(p => string.Concat(p.Runs.Select(r => r.Style.Italic ? $"*{r.Text}*" : r.Text)).Trim() + (p.ListMarker is null ? "" : " lista") + p.HeadingLevel + p.IsQuote)
            .Where(t => t is not ("0False" or "0True"))];
    }
}
