namespace Scrivener.Tests.Unit.Rtf.WhenReadingRtf;

public sealed class ForAnnotations : RtfReadingTestBase
{
    [Fact]
    public void RecognizesOneSplitBetweenGroupsAndParagraphs()
    {
        var document = Parse(@"{x \{\\Scrv_annot \\color=\{\\R=0.6\\G=0.1\\B=0.0\} \\te}{xt=one\par two}{ \\end_Scrv_annot\}} y");

        Assert.Equal("x one\ntwo y", document.PlainText);
        Assert.Equal("x [Annotation: one]\n\n[Annotation: two] y", document.ToMarkdown());
    }
}