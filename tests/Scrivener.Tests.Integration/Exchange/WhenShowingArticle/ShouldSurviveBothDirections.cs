using Scrivener.Core.Rtf.Models;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Images.Services;
using Scrivener.Wiki.Exchange.Services;

namespace Scrivener.Tests.Integration.Exchange.WhenShowingArticle;

public sealed class ShouldSurviveBothDirections : ArticleViewTestBase
{
    /// <summary>Random layouts: without changes the file stays identical, and after an edit importing again gives what the document has.</summary>
    [Test]
    public async Task ForRandomArticles()
    {
        ImportAll();
        WriteImage("map.png", TestImages.Png(10, 10));
        string[] lines =
        [
            "", "", "plain ł", "with [[Borys]] and [[Borys|him]]", "**[[Borys]]** *[[Gród Żmijowy|gród]]*", "[Borys](Borys.md) [[Nobody]]", "# Heading ł [[Borys]]",
            "### Third", "##### *Fifth ą* [[Borys]]", "> [!note]", "> [!tip]+ Title ł [[Borys]]", "> quote", "- [ ] task", "* [X] [[Borys]]", "- item",
            "    - [ ] deeper ę", "1. [x] number", "```sql", "```", "~~~", "| [[Borys]] | x |", "|a|[[Borys\\|him]]|", "|:--|--:|", "| --- | --- |", "| --- |", "| too | many | cells ó |", "| 1 |", "with `code` and `` `x` ``", "<b>[[Borys]]</b>", "`[[Borys]]`", "%% [[Borys]] %%", "---", "☐ sign", "  indented ę [[Borys]]",
            "<!--", "-->", "![[map.png]]", "with ![[map.png|20]] and ![m](../map.png)", "**![[map.png]]**", "- ![[map.png]]", "~~struck~~ and ==marked ł==", "~~[[Borys]]~~ ==**[[Borys|him]]**==", "### ~~Old~~ ==new==", "a == b ~~ c", "| ~~x~~ | ==[[Borys]]== |", "| ![[map.png\\|20]] | [[Borys]] |",
        ];
        var linked = new LinkedArticles(Opened, Store, TestParts.Merge);
        var comments = new Dictionary<string, DocumentComment>();
        var random = new Random(3);
        for (var round = 0; round < 1500; round++)
        {
            string Any() => string.Join('\n', Enumerable.Range(0, random.Next(1, 12)).Select(_ => lines[random.Next(lines.Length)]));
            var (source, other) = (Any(), Any());
            var view = linked.View(Ala, source);
            var document = TestParts.Merge.Render(view.Show(source), Opened.Styles);
            if (document.ToMarkdown().Length > 0)
            {
                await Assert.That(TestParts.Merge.Apply(source, document, comments, Opened.Styles, view)).IsEqualTo(source);
            }

            await Assert.That(view.Show(view.Show(source))).IsEqualTo(view.Show(source));
            var edited = TestParts.Merge.Render(view.Show(other), Opened.Styles);
            var merged = TestParts.Merge.Apply(source, edited, comments, Opened.Styles, view);
            await Assert.That(Words(TestParts.Merge.Render(view.Show(merged), Opened.Styles))).IsEqualTo(Words(edited));
        }

        // Fences and numbers depend on the neighbors; text and links must not be lost. An image from outside the article comes back as ![image].
        // Empty code blocks differ only in the fence, so the form from the article stays.
        static string Words(RtfDocument document) => string.Join('\n', document.Paragraphs
            .Select(p => p.Text.Replace(RtfDocument.ImageCharacter.ToString(), RtfDocument.ImageText, StringComparison.Ordinal).Trim())
            .Select(t => t is "~~~" or "```sql" ? "```" : t).Where(t => t.Length > 0));
    }
}