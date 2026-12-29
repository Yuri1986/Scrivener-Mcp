using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Markdown.WhenMergingMarkdown;

public sealed class ForUnchangedText : MarkdownMergeTestBase
{
    [Test]
    [Arguments("markdown")]
    [Arguments("wikilinks")]
    public async Task KeepsFixtureArticlesIdentical(string dialect)
    {
        var store = TestParts.Wiki(Path.Combine(TestProject.FixturesDirectory, "wiki", dialect));
        foreach (var a in store.List().Select(store.Read))
        {
            await Assert.That(Merge(a.Body, a.Body)).IsEqualTo(a.Body);
        }
    }

    [Test]
    public async Task KeepsAnyLayoutIdentical()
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
                await Assert.That(Merge(source, source)).IsEqualTo(source);
            }
        }
    }
}