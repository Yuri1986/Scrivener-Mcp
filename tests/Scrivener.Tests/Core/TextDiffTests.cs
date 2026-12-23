using Scrivener.Core.Text;

namespace Scrivener.Tests.Core;

public sealed class TextDiffTests
{
    [Theory]
    [InlineData("Żółw", "Żółw", "")]
    [InlineData("", "nowy", "+ nowy")]
    [InlineData("stary", "", "- stary")]
    [InlineData("Ala ma żółtego kota.", "Ala ma źrebaka i kota.", "~ Ala ma [-żółtego-]{+źrebaka i+} kota.")]
    [InlineData("Ala ma kota", "Ala ma kota.", "~ Ala ma kota{+.+}")]
    [InlineData("Raz dwa trzy. Cztery pięć.", "Raz dwa trzy.\nCztery pięć.", "~ Raz dwa trzy.[- -]{+¶+}Cztery pięć.")]
    [InlineData("Borys śpi pod drzewem.", "Nikt nic nie wie, naprawdę!", "- Borys śpi pod drzewem.\n+ Nikt nic nie wie, naprawdę!")]
    [InlineData("a\nb\nc\nd\ne\nf", "a\nb\nc\nd\ne\nnowe", "  … bez zmian, akapitów: 4\n  e\n- f\n+ nowe")]
    [InlineData("x\nb\nc\nd\nx", "b\nc\nd\ny", "- x\n  b\n  … bez zmian, akapitów: 1\n  d\n- x\n+ y")]
    public void Render_ShowsWhatChanged(string before, string after, string expected) =>
        Assert.Equal(expected, TextDiff.Render(before, after));

    /// <summary>Z wyniku bez ukrytych akapitów da się odtworzyć obie wersje, więc żadna zmiana nie ginie.</summary>
    [Fact]
    public void Render_LosesNothing()
    {
        string[] words = ["łódź", "ćma", "i", "Borys", ".", "świt", "\n", "\n"];
        var random = new Random(7);
        for (var round = 0; round < 2000; round++)
        {
            string Text() => string.Join(' ', Enumerable.Range(0, random.Next(12)).Select(_ => words[random.Next(words.Length)]));
            var (before, after) = (Text(), Text());
            var diff = TextDiff.Render(before, after);
            if (diff.Contains("… bez zmian", StringComparison.Ordinal) || before == after)
            {
                continue;
            }

            Assert.Equal(Letters(before), Letters(Side(diff, "+ ", @"\{\+.*?\+\}")));
            Assert.Equal(Letters(after), Letters(Side(diff, "- ", @"\[-.*?-\]")));
        }

        static string Letters(string text) => string.Concat(text.Where(c => char.IsLetter(c) || c == '.'));

        static string Side(string diff, string skippedLine, string skippedMark) => System.Text.RegularExpressions.Regex.Replace(
            string.Join('\n', diff.Split('\n').Where(l => !l.StartsWith(skippedLine, StringComparison.Ordinal))), skippedMark, "");
    }

    [Fact]
    public void Render_HugeRewriteIsShownWhole()
    {
        var before = string.Join('\n', Enumerable.Range(0, 5000).Select(i => $"stary {i}"));
        var after = string.Join('\n', Enumerable.Range(0, 5000).Select(i => $"nowy {i}"));

        var lines = TextDiff.Render(before, after).Split('\n');

        Assert.Equal(10_000, lines.Length);
        Assert.Equal("- stary 0", lines[0]);
        Assert.Equal("+ nowy 4999", lines[^1]);
    }
}
