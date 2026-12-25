using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Unit.Dialects.WhenWritingLink;

public sealed class ForMarkdownDialect
{
    private const string Ala = "Postacie/Ala.md";

    [Test]
    [Arguments("Postacie/Borys.md", "[x](Borys.md)")]
    [Arguments("Miejsca/Gród (old) #1.md", "[x](<../Miejsca/Gród (old) %231.md>)")]
    [Arguments("File.md", "[x](../File.md)")]
    public async Task WritesRelativeLinks(string target, string expected)
    {
        var dialect = TestParts.Dialects.Plain;

        await Assert.That(dialect.Write(target, "x", Ala, [])).IsEqualTo(expected);
        await Assert.That(dialect.Resolve(dialect.FindLinks(expected).Single(), Ala, [target])).IsEqualTo(target);
    }
}