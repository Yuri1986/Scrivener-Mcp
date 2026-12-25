using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Text.WhenMergingMarkdown;

public sealed class ForUnchangedText : MarkdownMergeTestBase
{
    [Theory]
    [InlineData("markdown")]
    [InlineData("wikilinks")]
    public void KeepsFixtureArticlesIdentical(string dialect)
    {
        var store = TestParts.Wiki(Path.Combine(TestProject.FixturesDirectory, "wiki", dialect));
        Assert.All(store.List().Select(store.Read), a => Assert.Equal(a.Body, Merge(a.Body, a.Body)));
    }

    [Fact]
    public void KeepsAnyLayoutIdentical()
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
            if (TestParts.Merge.Render(source, Styles).ToMarkdown().Length > 0)
            {
                Assert.Equal(source, Merge(source, source));
            }
        }
    }
}