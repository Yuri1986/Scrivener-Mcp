namespace Scrivener.Tests.Unit.Rtf.WhenReadingRtf;

public sealed class ForEmphasis : RtfReadingTestBase
{
    [Test]
    public async Task KeepsSpacesOutsideAndMergesRuns() =>
        await Assert.That(Parse(@"{a }{\b1 b}{\b1 c }{\i1 d}{ e}").ToMarkdown()).IsEqualTo("a **bc** *d* e");
}