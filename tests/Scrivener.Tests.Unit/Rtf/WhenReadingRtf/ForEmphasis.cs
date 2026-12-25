namespace Scrivener.Tests.Unit.Rtf.WhenReadingRtf;

public sealed class ForEmphasis : RtfReadingTestBase
{
    [Fact]
    public void KeepsSpacesOutsideAndMergesRuns() =>
        Assert.Equal("a **bc** *d* e", Parse(@"{a }{\b1 b}{\b1 c }{\i1 d}{ e}").ToMarkdown());
}