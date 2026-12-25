using System.Text;

using Scrivener.Core.Rtf.Models;
using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Unit.Rtf.WhenReadingRtf;

public sealed class ForParagraphStyles : RtfReadingTestBase
{
    [Theory]
    [InlineData(StyleRole.Quote, "before\n\n> a\n>\n> b\n\nafter")]
    [InlineData(StyleRole.Code, "before\n\n```\na\nb\n```\n\nafter")]
    public void StyleOpenedAtTheEndOfParagraph_BelongsToTheNextOne(StyleRole role, string expected) =>
        Assert.Equal(expected, TestParts.Rtf.Read(
            Encoding.Latin1.GetBytes(Header + @"before<$Scr_Ps::0>\par a\par b<!$Scr_Ps::0>\par after}"), _ => role).ToMarkdown());

    [Fact]
    public void StyleOpenedInsideParagraph_CoversThatParagraph() =>
        Assert.Equal("> a\n>\n> b\n\nc", TestParts.Rtf.Read(
            Encoding.Latin1.GetBytes(Header + @"<$Scr_Ps::0>a\par b<!$Scr_Ps::0>\par c}"), _ => StyleRole.Quote).ToMarkdown());
}