namespace Scrivener.Tests.Integration.Markdown.WhenWritingMarkdownAsRtf;

public sealed class ForOtherSpellings : MarkdownRoundTripTestBase
{
    [Test]
    [Arguments("one\ntwo", "one\n\ntwo")]
    [Arguments("__a__ _b_ \\_c\\_", "**a** *b* _c_")]
    [Arguments("**a *b* c** d", "**a** ***b*** **c** d")]
    [Arguments("***a** b*", "***a*** *b*")]
    [Arguments("~~**a** b~~ ==*c*==", "~~**a** b~~ *==c==*")]
    [Arguments("* a\n\n* b\n  more", "- a\n- b more")]
    [Arguments("- a\n\n1. b", "- a\n1. b")]
    [Arguments("~~~csharp\n# *not* a heading\n~~~\n# yes", "```\n# *not* a heading\n```\n\n# yes")]
    [Arguments("```\n```", "```\n```")]
    [Arguments("```\nunclosed\n", "```\nunclosed\n```")]
    [Arguments("````\n```\n````", "````\n```\n````")]
    [Arguments("**unclosed and *also", "\\*\\*unclosed and \\*also")]
    public async Task IsNormalized(string markdown, string expected) => await Assert.That(RoundTrip(markdown)).IsEqualTo(expected);
}