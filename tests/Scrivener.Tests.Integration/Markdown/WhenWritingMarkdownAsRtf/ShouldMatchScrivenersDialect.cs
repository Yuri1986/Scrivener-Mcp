using System.Text;

using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Markdown.WhenWritingMarkdownAsRtf;

public sealed class ShouldMatchScrivenersDialect : MarkdownRoundTripTestBase
{
    /// <summary>The key fragments must look the way Scrivener writes them (tests/fixtures/style).</summary>
    [Test]
    public async Task InKeyFragments()
    {
        var directory = Path.Combine(TestProject.FixturesDirectory, "style");
        var original = File.ReadAllBytes(Path.Combine(directory, "content.rtf"));
        var scrivener = Encoding.Latin1.GetString(original);

        // The template already has its own lists, which must not be duplicated.
        var (bytes, used) = TestParts.Writer.FromMarkdown("# Dawn Ś\n- a\n- b\n\nx\n1. c\n2. d\n\n> quote", original, Styles);
        var rtf = Encoding.Latin1.GetString(bytes);

        await Assert.That(Encoding.ASCII.GetString(used!)).IsEqualTo(File.ReadAllText(Path.Combine(directory, "content.styles")));
        await Assert.That(bytes).DoesNotContain(b => b > 127);
        foreach (var part in new[]
        {
            Between(scrivener, "{\\*\\listtable", "\\paperw"),
            Between(scrivener, "{\\rtf1", "{\\*\\listtable"),
            @"\sb260\sl262\slmult1\ltrch\loch {",
            @"{\listtext" + "\t" + @"\f0\fs24\b0\i0 \uc0\u8226 " + "\t}",
            "\\par\\plain \\ilvl0{\\listtext\t\\f0\\fs24\\b0\\i0 2.\t}",
            @"\fs36\b1\i0 <$Scr_Ps::0><$Scr_H::1>",
            "<$Scr_Ps::1>",
        })
        {
            await Assert.That(scrivener).Contains(part);
            await Assert.That(rtf).Contains(part);
        }

        static string Between(string text, string from, string to)
        {
            var start = text.IndexOf(from, StringComparison.Ordinal);
            return text[start..text.IndexOf(to, start, StringComparison.Ordinal)];
        }
    }

    /// <summary>The codes and the color of the toolbar highlighter (docs/FORMAT.md, 3.2).</summary>
    [Test]
    [Arguments("{\\colortbl;\\red0\\green0\\blue0;}", "{\\colortbl;\\red0\\green0\\blue0;\\red255\\green250\\blue145;}", 2)]
    [Arguments("{\\colortbl;\\red255\\green250\\blue145;\\red0\\green0\\blue0;}", "{\\colortbl;\\red255\\green250\\blue145;\\red0\\green0\\blue0;}", 1)]
    [Arguments("", "{\\colortbl;\\red255\\green250\\blue145;}", 1)]
    public async Task InStrikethroughAndHighlight(string colors, string expectedColors, int number)
    {
        var template = Encoding.Latin1.GetBytes("{\\rtf1\\ansi{\\fonttbl{\\f0\\fcharset238 A;}}" + colors + "\\f0\\fs24\\pard x}");

        var rtf = Encoding.Latin1.GetString(TestParts.Writer.FromMarkdown("~~a~~ ==b==", template, Styles).Rtf);

        await Assert.That(rtf).Contains(expectedColors);
        await Assert.That(rtf).Contains(@"{\f0\fs24\b0\i0\strike\strikec0 a}");
        await Assert.That(rtf).Contains($@"{{\f0\fs24\b0\i0\cb{number}\highlight{number} b}}");
    }
}