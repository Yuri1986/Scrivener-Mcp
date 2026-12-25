using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Core;

public sealed class TextDiffTests
{
    [Theory]
    [InlineData("Żółw", "Żółw", "")]
    [InlineData("", "new", "+ new")]
    [InlineData("old", "", "- old")]
    [InlineData("Ala has the żółty cat.", "Ala has the źrebak and cat.", "~ Ala has the [-żółty-]{+źrebak and+} cat.")]
    [InlineData("Ala has a cat", "Ala has a cat.", "~ Ala has a cat{+.+}")]
    [InlineData("One two three. Four pięć.", "One two three.\nFour pięć.", "~ One two three.[- -]{+¶+}Four pięć.")]
    [InlineData("Borys sleeps under a tree.", "Nobody knows anything, źdźbło!", "- Borys sleeps under a tree.\n+ Nobody knows anything, źdźbło!")]
    [InlineData("a\nb\nc\nd\ne\nf", "a\nb\nc\nd\ne\nnew", "  … unchanged paragraphs: 4\n  e\n- f\n+ new")]
    [InlineData("x\nb\nc\nd\nx", "b\nc\nd\ny", "- x\n  b\n  … unchanged paragraphs: 1\n  d\n- x\n+ y")]
    public void Render_ShowsWhatChanged(string before, string after, string expected) =>
        Assert.Equal(expected, TestParts.Diff.Render(before, after));

    /// <summary>Both versions can be recreated from a result without hidden paragraphs, so no change is lost.</summary>
    [Fact]
    public void Render_LosesNothing()
    {
        string[] words = ["łódź", "ćma", "i", "Borys", ".", "świt", "\n", "\n"];
        var random = new Random(7);
        for (var round = 0; round < 2000; round++)
        {
            string Text() => string.Join(' ', Enumerable.Range(0, random.Next(12)).Select(_ => words[random.Next(words.Length)]));
            var (before, after) = (Text(), Text());
            var diff = TestParts.Diff.Render(before, after);
            if (diff.Contains("… unchanged", StringComparison.Ordinal) || before == after)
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
        var before = string.Join('\n', Enumerable.Range(0, 5000).Select(i => $"old {i}"));
        var after = string.Join('\n', Enumerable.Range(0, 5000).Select(i => $"new {i}"));

        var lines = TestParts.Diff.Render(before, after).Split('\n');

        Assert.Equal(10_000, lines.Length);
        Assert.Equal("- old 0", lines[0]);
        Assert.Equal("+ new 4999", lines[^1]);
    }
}