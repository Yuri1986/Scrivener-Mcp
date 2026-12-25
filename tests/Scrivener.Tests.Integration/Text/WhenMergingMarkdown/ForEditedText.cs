namespace Scrivener.Tests.Integration.Text.WhenMergingMarkdown;

public sealed class ForEditedText : MarkdownMergeTestBase
{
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
}