namespace Scrivener.Tests.Unit.Rtf.WhenReadingRtf;

public sealed class ForEncodedText : RtfReadingTestBase
{
    [Theory]
    [InlineData(@"\u347\'9Cwieca", "świeca")]
    [InlineData(@"\u55357\'3F\u56898\'3F!", "🙂!")]
    [InlineData(@"\u-10179\'3F\u-8638\'3F", "🙂")]
    [InlineData(@"\uc2\u347\'9C\'9Cx", "śx")]
    [InlineData(@"{\uc0\u347}x", "śx")]
    [InlineData(@"\f0 \'9C", "ś")]
    [InlineData(@"\f1 \'E9", "é")]
    [InlineData(@"a \hich\f0 \emdash \loch\f0  b", "a — b")]
    [InlineData(@"\{a\\b\}", @"{a\b}")]
    [InlineData("a\nb", "ab")]
    [InlineData(@"{\*\unknown secret}visible", "visible")]
    [InlineData(@"a{ }\par b\tab c", "a\nb\tc")]
    public void IsDecoded(string body, string expected) => Assert.Equal(expected, Parse(body).PlainText);
}