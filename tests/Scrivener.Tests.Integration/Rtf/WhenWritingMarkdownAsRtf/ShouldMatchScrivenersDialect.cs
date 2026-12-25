using System.Text;

using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Rtf.WhenWritingMarkdownAsRtf;

public sealed class ShouldMatchScrivenersDialect : MarkdownRoundTripTestBase
{
    /// <summary>The key fragments must look the way Scrivener writes them (tests/fixtures/style).</summary>
    [Fact]
    public void InKeyFragments()
    {
        var directory = Path.Combine(TestProject.FixturesDirectory, "style");
        var original = File.ReadAllBytes(Path.Combine(directory, "content.rtf"));
        var scrivener = Encoding.Latin1.GetString(original);

        // The template already has its own lists, which must not be duplicated.
        var (bytes, used) = TestParts.Writer.FromMarkdown("# Dawn Ś\n- a\n- b\n\nx\n1. c\n2. d\n\n> quote", original, Styles);
        var rtf = Encoding.Latin1.GetString(bytes);

        Assert.Equal(File.ReadAllText(Path.Combine(directory, "content.styles")), Encoding.ASCII.GetString(used!));
        Assert.DoesNotContain(bytes, b => b > 127);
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
            Assert.Contains(part, scrivener, StringComparison.Ordinal);
            Assert.Contains(part, rtf, StringComparison.Ordinal);
        }

        static string Between(string text, string from, string to)
        {
            var start = text.IndexOf(from, StringComparison.Ordinal);
            return text[start..text.IndexOf(to, start, StringComparison.Ordinal)];
        }
    }
}