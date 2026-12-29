using Scrivener.Tests.Common.Composition.Services;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Markdown.WhenMergingMarkdown;

public sealed class ShouldRenderAsTheEditedDocument : MarkdownMergeTestBase
{
    /// <summary>After every edit, importing again gives exactly what is in Scrivener.</summary>
    [Test]
    public async Task ForRandomEdits()
    {
        string[] lines = ["paragraph", "second *in italics*", "# Heading ł", "* item", "    * deeper ę", "1. number", "> quote", "[[Ala]]", ""];
        var random = new Random(5);
        for (var round = 0; round < 1500; round++)
        {
            string Text() => string.Join('\n', Enumerable.Range(0, random.Next(1, 10)).Select(_ => lines[random.Next(lines.Length)]));
            var (source, edited) = (Text(), Text());

            await Assert.That(Plain(Merge(source, edited))).IsEquivalentTo(Plain(edited), CollectionOrdering.Matching);
        }

        // The number and indentation of a list depend on the neighbors, so only the text with its formatting is compared.
        List<string> Plain(string markdown) => [.. TestParts.Merge.Render(markdown, Styles).Paragraphs
            .Select(p => string.Concat(p.Runs.Select(r => r.Style.Italic ? $"*{r.Text}*" : r.Text)).Trim() + (p.ListMarker is null ? "" : " list") + p.HeadingLevel + p.IsQuote)
            .Where(t => t is not ("0False" or "0True"))];
    }
}