using System.Text;

using Scrivener.Core.Rtf.Models;
using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Unit.Rtf.WhenReadingRtf;

public sealed class ForParagraphStyles : RtfReadingTestBase
{
    [Test]
    [Arguments(StyleRole.Quote, "before\n\n> a\n>\n> b\n\nafter")]
    [Arguments(StyleRole.Code, "before\n\n```\na\nb\n```\n\nafter")]
    public async Task StyleOpenedAtTheEndOfParagraph_BelongsToTheNextOne(StyleRole role, string expected) =>
        await Assert.That(TestParts.Rtf.Read(
            Encoding.Latin1.GetBytes(Header + @"before<$Scr_Ps::0>\par a\par b<!$Scr_Ps::0>\par after}"), _ => role).ToMarkdown()).IsEqualTo(expected);

    [Test]
    public async Task StyleOpenedInsideParagraph_CoversThatParagraph() =>
        await Assert.That(TestParts.Rtf.Read(
            Encoding.Latin1.GetBytes(Header + @"<$Scr_Ps::0>a\par b<!$Scr_Ps::0>\par c}"), _ => StyleRole.Quote).ToMarkdown()).IsEqualTo("> a\n>\n> b\n\nc");
}