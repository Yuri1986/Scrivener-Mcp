using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Unit.Dialects.WhenWritingLink;

public sealed class ForMarkdownDialect
{
    private const string Ala = "Postacie/Ala.md";

    [Theory]
    [InlineData("Postacie/Borys.md", "[x](Borys.md)")]
    [InlineData("Miejsca/Gród (old) #1.md", "[x](<../Miejsca/Gród (old) %231.md>)")]
    [InlineData("File.md", "[x](../File.md)")]
    public void WritesRelativeLinks(string target, string expected)
    {
        var dialect = TestParts.Dialects.Plain;

        Assert.Equal(expected, dialect.Write(target, "x", Ala, []));
        Assert.Equal(target, dialect.Resolve(Assert.Single(dialect.FindLinks(expected)), Ala, [target]));
    }
}