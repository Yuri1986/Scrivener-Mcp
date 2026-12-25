namespace Scrivener.Tests.Integration.Rtf.WhenWritingMarkdownAsRtf;

public sealed class ForSupportedMarkdown : MarkdownRoundTripTestBase
{
    [Theory]
    [InlineData("Zażółć **gęślą** *jaźń* and ***oba***. 🙂")]
    [InlineData("# Title ł\n\nParagraph\n\n## Subtitle with *italics*")]
    [InlineData("> quote **strong**\n>\n> second\n\nafter the quote")]
    [InlineData("- a\n- b\n    - c\n    - d\n- e")]
    [InlineData("3. three\n4. four\n    1. one\n    2. two\n5. five ęć")]
    [InlineData("[page ż](https://example.com/ąę_(x)) and [scene](scrivlnk://021E7A6D-B6AC-4B12-926C-90E27256A828)")]
    [InlineData("[article ł](characters/ala.md), [[Ala|alias]], ![[map.png]], ![picture](https://example.com/a.png)")]
    [InlineData("### No style in the project")]
    [InlineData("| a | b |\n| --- | --- |\n| 1 *x* | `k` \\| ż |")]
    [InlineData("before\n\n| a |\n| --- |\n\n| b |\n| --- |\n|  |\n\n- after")]
    [InlineData("| a | b |\n\nnot a table")]
    [InlineData("**`bold code *x*`** and ``a`b``")]
    [InlineData("---")]
    [InlineData("a\n\n```\ncode *x* żółć\n\n    indented \\\\ {}\n```\n\nb")]
    [InlineData("> [!note] Warning")]
    [InlineData("<div class=\"x\">html</div>")]
    [InlineData("snake_case_name, 2 \\* 3, {braces}, C:\\Writing, `code`")]
    public void SurvivesRoundTrip(string markdown) => Assert.Equal(markdown, RoundTrip(markdown));
}