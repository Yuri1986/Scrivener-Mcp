using Scrivener.Core.Text.Services;

namespace Scrivener.Tests.Unit.Text.WhenDecodingCodePage;

public sealed class ForWindowsCodePages
{
    /// <summary>Code pages that .NET offers outside Windows only after the server registers them.</summary>
    [Test]
    [Arguments(1250, new byte[] { 0x5A, 0x61, 0xBF, 0xF3, 0xB3, 0xE6, 0x20, 0x67, 0xEA, 0x9C, 0x6C, 0xB9, 0x20, 0x6A, 0x61, 0x9F, 0xF1 }, "Zażółć gęślą jaźń")]
    [Arguments(1252, new byte[] { 0xE9 }, "é")]
    public async Task DecodesItsLetters(int codePage, byte[] bytes, string expected) =>
        await Assert.That(new CodePages().EncodingOf(codePage).GetString(bytes)).IsEqualTo(expected);
}