using System.Text;

using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Unit.Rtf.WhenReadingRtf;

public sealed class ForBrokenFile : RtfReadingTestBase
{
    [Theory]
    [InlineData("plain text")]
    [InlineData(@"{\rtf1 truncated ż")]
    public void Throws(string content) =>
        Assert.Throws<InvalidDataException>(() => TestParts.Rtf.Read(Encoding.UTF8.GetBytes(content)));
}