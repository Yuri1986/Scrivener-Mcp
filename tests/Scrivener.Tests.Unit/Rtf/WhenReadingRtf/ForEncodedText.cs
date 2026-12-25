namespace Scrivener.Tests.Unit.Rtf.WhenReadingRtf;

public sealed class ForEncodedText : RtfReadingTestBase
{
    [Test]
    [Arguments(@"\u347\'9Cwieca", "świeca")]
    [Arguments(@"\u55357\'3F\u56898\'3F!", "🙂!")]
    [Arguments(@"\u-10179\'3F\u-8638\'3F", "🙂")]
    [Arguments(@"\uc2\u347\'9C\'9Cx", "śx")]
    [Arguments(@"{\uc0\u347}x", "śx")]
    [Arguments(@"\f0 \'9C", "ś")]
    [Arguments(@"\f1 \'E9", "é")]
    [Arguments(@"a \hich\f0 \emdash \loch\f0  b", "a — b")]
    [Arguments(@"\{a\\b\}", @"{a\b}")]
    [Arguments("a\nb", "ab")]
    [Arguments(@"{\*\unknown secret}visible", "visible")]
    [Arguments(@"a{ }\par b\tab c", "a\nb\tc")]
    public async Task IsDecoded(string body, string expected) => await Assert.That(Parse(body).PlainText).IsEqualTo(expected);
}