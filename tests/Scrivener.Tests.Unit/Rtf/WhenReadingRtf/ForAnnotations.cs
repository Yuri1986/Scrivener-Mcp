namespace Scrivener.Tests.Unit.Rtf.WhenReadingRtf;

public sealed class ForAnnotations : RtfReadingTestBase
{
    [Test]
    public async Task RecognizesOneSplitBetweenGroupsAndParagraphs()
    {
        var document = Parse(@"{x \{\\Scrv_annot \\color=\{\\R=0.6\\G=0.1\\B=0.0\} \\te}{xt=one\par two}{ \\end_Scrv_annot\}} y");

        await Assert.That(document.PlainText).IsEqualTo("x one\ntwo y");
        await Assert.That(document.ToMarkdown()).IsEqualTo("x [Annotation: one]\n\n[Annotation: two] y");
    }
}