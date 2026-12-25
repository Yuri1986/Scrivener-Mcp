using Scrivener.Core.Rtf.Models;
using Scrivener.Core.Text.Models;
using Scrivener.Core.Text.Services;
using Scrivener.Tests.Infrastructure;
using Scrivener.Wiki.Storage.Services;

namespace Scrivener.Tests.Core;

public sealed class MarkdownMergeTests : IDisposable
{
    private const string Source =
        "\n# Title ł #\nFirst paragraph.\nSecond line _in italics_.\n\n\n* star\n* second\n  continuation\n  * deep ę\n\n> quote\n>\n> second\n\n```\ncode\n\n  code 2\n```\n1) one\n1) two\n\nThe end.";

    private readonly TestProject _files = new();
    private readonly StyleSheet _styles;

    public MarkdownMergeTests() => _styles = _files.Open().Styles;

    public void Dispose() => _files.Dispose();

    /// <summary>A document with the content <paramref name="edited"/> merged into <paramref name="source"/>.</summary>
    private string Merge(string source, string edited) =>
        MarkdownMerge.Apply(source, MarkdownMerge.Render(edited, _styles), new Dictionary<string, DocumentComment>(), _styles);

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
            "", "", "paragraph", "paragraph", "# Heading ł", "### Third", "* item", "- item", "    - deeper ę", "  1. number", "3) number", "> quote", ">",
            "```", "~~~", "---", "| a | b |", "|---|:-:|", "| `x` |", "`code` in text", "<div>", "  indented", "**bold** and _italics_", "star \\* and * loose", "[[Ala|link]] ![[embed]]", "- ", "\ttab",
        ];
        var random = new Random(11);
        for (var round = 0; round < 1500; round++)
        {
            var end = random.Next(3) == 0 ? "\r\n" : "\n";
            var source = string.Join(end, Enumerable.Range(0, random.Next(1, 14)).Select(_ => lines[random.Next(lines.Length)]));
            // An empty document has no paragraphs, so there is nothing to keep.
            if (MarkdownMerge.Render(source, _styles).ToMarkdown().Length > 0)
            {
                Assert.Equal(source, Merge(source, source));
            }
        }
    }

    [Theory]
    [InlineData("First paragraph.", "First changed paragraph.")]
    [InlineData("* second\n  continuation", "* another")]
    [InlineData("  * deep ę", "  * deeper ę")]
    [InlineData("The end.", "The end **bold**.")]
    [InlineData("> second", "> third")]
    public void ChangedParagraph_LeavesTheRestUntouched(string old, string changed)
    {
        var expected = Source.Replace(old, changed, StringComparison.Ordinal);

        Assert.Equal(expected, Merge(Source, expected));
    }

    [Theory]
    [InlineData("a\n\nb\n", "a\n\nnew\n\nb", "a\n\nnew\n\nb\n")]
    [InlineData("a\nb\n", "a\nb\nnew", "a\nb\n\nnew\n")]
    [InlineData("* a\n* b\n", "- a\n- new\n- b", "* a\n- new\n* b\n")]
    [InlineData("a\n\nb\n\nc", "a\n\nc", "a\n\nc")]
    [InlineData("a\n", "", "")]
    [InlineData("", "new", "new\n")]
    [InlineData("a\r\n\r\nb\r\n", "a\n\nb\n\nc", "a\r\n\r\nb\r\n\r\nc\r\n")]
    public void AddedAndRemovedParagraphs(string source, string edited, string expected) => Assert.Equal(expected, Merge(source, edited));

    /// <summary>After every edit, importing again gives exactly what is in Scrivener.</summary>
    [Fact]
    public void Result_AlwaysRendersAsTheDocument()
    {
        string[] lines = ["paragraph", "second *in italics*", "# Heading ł", "* item", "    * deeper ę", "1. number", "> quote", "[[Ala]]", ""];
        var random = new Random(5);
        for (var round = 0; round < 1500; round++)
        {
            string Text() => string.Join('\n', Enumerable.Range(0, random.Next(1, 10)).Select(_ => lines[random.Next(lines.Length)]));
            var (source, edited) = (Text(), Text());

            Assert.Equal(Plain(edited), Plain(Merge(source, edited)));
        }

        // The number and indentation of a list depend on the neighbors, so only the text with its formatting is compared.
        List<string> Plain(string markdown) => [.. MarkdownMerge.Render(markdown, _styles).Paragraphs
            .Select(p => string.Concat(p.Runs.Select(r => r.Style.Italic ? $"*{r.Text}*" : r.Text)).Trim() + (p.ListMarker is null ? "" : " list") + p.HeadingLevel + p.IsQuote)
            .Where(t => t is not ("0False" or "0True"))];
    }

    [Fact]
    public void PolishMarkers_AreComparedInEnglish() => Assert.Equal(
        "a ![image] [Annotation: x]\n[^1]: Footnote: y\n[^2]: Comment: z\n![obraz](a.png) Przypis: stays",
        PolishMarkers.ToEnglish("a ![obraz] [Adnotacja: x]\n[^1]: Przypis: y\n[^2]: Komentarz: z\n![obraz](a.png) Przypis: stays"));
}