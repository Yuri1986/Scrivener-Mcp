using Scrivener.Core.Rtf.Models;

namespace Scrivener.Tests.Integration.Rtf.WhenWritingMarkdownAsRtf;

public sealed class ForProjectWithoutStyles : MarkdownRoundTripTestBase
{
    [Fact]
    public void KeepsHeadingAndQuoteAsText() => Assert.Equal("# Title ł\n\n> quote", RoundTrip("# Title ł\n> quote", StyleSheet.Empty));

    [Fact]
    public void KeepsCodeFence() => Assert.Equal("```sql\ncode *x*\n\n  more\n```\n\nb", RoundTrip("```sql\ncode *x*\n\n  more\n```\nb", StyleSheet.Empty));
}