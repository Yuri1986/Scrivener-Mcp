using Scrivener.Core.Text.Services;

namespace Scrivener.Tests.Core;

public class CodePagesTests
{
    [Fact]
    public void EncodingOf_1250_DecodesPolishLetters()
    {
        // “Zażółć gęślą jaźń” in Windows-1250.
        byte[] bytes =
        [
            0x5A, 0x61, 0xBF, 0xF3, 0xB3, 0xE6, 0x20,
            0x67, 0xEA, 0x9C, 0x6C, 0xB9, 0x20,
            0x6A, 0x61, 0x9F, 0xF1,
        ];

        var text = new CodePages().EncodingOf(1250).GetString(bytes);

        Assert.Equal("Zażółć gęślą jaźń", text);
    }

    [Fact]
    public void EncodingOf_1252_IsAvailable()
    {
        Assert.Equal("é", new CodePages().EncodingOf(1252).GetString([0xE9]));
    }
}