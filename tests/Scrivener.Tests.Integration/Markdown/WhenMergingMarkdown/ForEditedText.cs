namespace Scrivener.Tests.Integration.Markdown.WhenMergingMarkdown;

public sealed class ForEditedText : MarkdownMergeTestBase
{
    [Test]
    [Arguments("First paragraph.", "First changed paragraph.")]
    [Arguments("* second\n  continuation", "* another")]
    [Arguments("  * deep ę", "  * deeper ę")]
    [Arguments("The end.", "The end **bold**.")]
    [Arguments("> second", "> third")]
    public async Task ChangedParagraph_LeavesTheRestUntouched(string old, string changed)
    {
        var expected = Source.Replace(old, changed, StringComparison.Ordinal);

        await Assert.That(Merge(Source, expected)).IsEqualTo(expected);
    }

    [Test]
    [Arguments("a\n\nb\n", "a\n\nnew\n\nb", "a\n\nnew\n\nb\n")]
    [Arguments("a\nb\n", "a\nb\nnew", "a\nb\n\nnew\n")]
    [Arguments("* a\n* b\n", "- a\n- new\n- b", "* a\n- new\n* b\n")]
    [Arguments("a\n\nb\n\nc", "a\n\nc", "a\n\nc")]
    [Arguments("a\n", "", "")]
    [Arguments("", "new", "new\n")]
    [Arguments("a\r\n\r\nb\r\n", "a\n\nb\n\nc", "a\r\n\r\nb\r\n\r\nc\r\n")]
    public async Task AddedAndRemovedParagraphs(string source, string edited, string expected) => await Assert.That(Merge(source, edited)).IsEqualTo(expected);
}