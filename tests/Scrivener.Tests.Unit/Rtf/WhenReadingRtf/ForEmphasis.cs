namespace Scrivener.Tests.Unit.Rtf.WhenReadingRtf;

public sealed class ForEmphasis : RtfReadingTestBase
{
    [Test]
    public async Task KeepsSpacesOutsideAndMergesRuns() =>
        await Assert.That(Parse(@"{a }{\b1 b}{\b1 c }{\i1 d}{ e}").ToMarkdown()).IsEqualTo("a **bc** *d* e");

    /// <summary>The codes as Scrivener writes them, and then switched off.</summary>
    [Test]
    [Arguments(@"{\f0\fs24\b0\i0\strike\strikec0 struck} on", "~~struck~~ on")]
    [Arguments(@"{\f0\fs24\b0\i0\cf4\cb5\highlight5 marked} on", "==marked== on")]
    [Arguments(@"{\b1\strike\cb5\highlight5 all} on", "**~~==all==~~** on")]
    [Arguments(@"\strike\highlight5 a\strike0\highlight0  b", "~~==a==~~ b")]
    [Arguments(@"\strike\highlight5 a\plain  b", "~~==a==~~ b")]
    public async Task ShowsStrikethroughAndHighlight(string rtf, string expected) => await Assert.That(Parse(rtf).ToMarkdown()).IsEqualTo(expected);

    /// <summary>The marks would be read back differently, so the text matters more.</summary>
    [Test]
    [Arguments(@"{\highlight5 a == b}", "a == b")]
    [Arguments(@"{\strike ~a}", "~a")]
    public async Task DropsMarksThatTheTextWouldBreak(string rtf, string expected) => await Assert.That(Parse(rtf).ToMarkdown()).IsEqualTo(expected);
}