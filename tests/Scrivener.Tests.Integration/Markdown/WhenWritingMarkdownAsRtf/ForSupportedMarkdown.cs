namespace Scrivener.Tests.Integration.Markdown.WhenWritingMarkdownAsRtf;

public sealed class ForSupportedMarkdown : MarkdownRoundTripTestBase
{
    [Test]
    [Arguments("Zażółć **gęślą** *jaźń* and ***oba***. 🙂")]
    [Arguments("# Title ł\n\nParagraph\n\n## Subtitle with *italics*")]
    [Arguments("> quote **strong**\n>\n> second\n\nafter the quote")]
    [Arguments("- a\n- b\n    - c\n    - d\n- e")]
    [Arguments("3. three\n4. four\n    1. one\n    2. two\n5. five ęć")]
    [Arguments("[page ż](https://example.com/ąę_(x)) and [scene](scrivlnk://021E7A6D-B6AC-4B12-926C-90E27256A828)")]
    [Arguments("[article ł](characters/ala.md), [[Ala|alias]], ![[map.png]], ![picture](https://example.com/a.png)")]
    [Arguments("### No style in the project")]
    [Arguments("| a | b |\n| --- | --- |\n| 1 *x* | `k` \\| ż |")]
    [Arguments("before\n\n| a |\n| --- |\n\n| b |\n| --- |\n|  |\n\n- after")]
    [Arguments("| a | b |\n\nnot a table")]
    [Arguments("**`bold code *x*`** and ``a`b``")]
    [Arguments("~~struck ż~~, ==marked== and par==t==ial, **~~==all==~~**")]
    [Arguments("==[page](https://example.com/) with **bold** and `code`== and ~~==[a](https://example.com/) b==~~")]
    [Arguments("~~one~~~~==two==~~ ==`code`==")]
    [Arguments("| ~~a~~ | ==b== |\n| --- | --- |\n| ==c== | ~~d~~ |")]
    [Arguments("a == b, c == d, ~x~, ~~~x~~~, ===x===, ~~ x ~~ and ~~unclosed")]
    [Arguments("---")]
    [Arguments("a\n\n```\ncode *x* żółć\n\n    indented \\\\ {}\n```\n\nb")]
    [Arguments("> [!note] Warning")]
    [Arguments("<div class=\"x\">html</div>")]
    [Arguments("snake_case_name, 2 \\* 3, {braces}, C:\\Writing, `code`")]
    public async Task SurvivesRoundTrip(string markdown) => await Assert.That(RoundTrip(markdown)).IsEqualTo(markdown);
}