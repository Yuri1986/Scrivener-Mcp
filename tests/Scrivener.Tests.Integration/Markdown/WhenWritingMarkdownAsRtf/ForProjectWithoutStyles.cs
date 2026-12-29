using Scrivener.Core.Rtf.Models;

namespace Scrivener.Tests.Integration.Markdown.WhenWritingMarkdownAsRtf;

public sealed class ForProjectWithoutStyles : MarkdownRoundTripTestBase
{
    [Test]
    public async Task KeepsHeadingAndQuoteAsText() => await Assert.That(RoundTrip("# Title ł\n> quote", StyleSheet.Empty)).IsEqualTo("# Title ł\n\n> quote");

    [Test]
    public async Task KeepsCodeFence() => await Assert.That(RoundTrip("```sql\ncode *x*\n\n  more\n```\nb", StyleSheet.Empty)).IsEqualTo("```sql\ncode *x*\n\n  more\n```\n\nb");
}