using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Unit.Text.WhenRenderingDiff;

public sealed class ShouldLoseNothing
{
    /// <summary>Both versions can be recreated from a result without hidden paragraphs, so no change is lost.</summary>
    [Fact]
    public void ForRandomTexts()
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
}