namespace Scrivener.Tests.Integration.Rtf.WhenWritingMarkdownAsRtf;

public sealed class ForOtherSpellings : MarkdownRoundTripTestBase
{
    [Theory]
    [InlineData("one\ntwo", "one\n\ntwo")]
    [InlineData("__a__ _b_ \\_c\\_", "**a** *b* _c_")]
    [InlineData("**a *b* c** d", "**a** ***b*** **c** d")]
    [InlineData("***a** b*", "***a*** *b*")]
    [InlineData("* a\n\n* b\n  more", "- a\n- b more")]
    [InlineData("- a\n\n1. b", "- a\n1. b")]
    [InlineData("~~~csharp\n# *not* a heading\n~~~\n# yes", "```\n# *not* a heading\n```\n\n# yes")]
    [InlineData("```\n```", "```\n```")]
    [InlineData("```\nunclosed\n", "```\nunclosed\n```")]
    [InlineData("````\n```\n````", "````\n```\n````")]
    [InlineData("**unclosed and *also", "\\*\\*unclosed and \\*also")]
    public void IsNormalized(string markdown, string expected) => Assert.Equal(expected, RoundTrip(markdown));
}