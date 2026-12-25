using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Unit.Text.WhenRenderingDiff;

public sealed class ForChangedText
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
    public void ShowsWhatChanged(string before, string after, string expected) =>
        Assert.Equal(expected, TestParts.Diff.Render(before, after));

    [Fact]
    public void ShowsHugeRewriteWhole()
    {
        var before = string.Join('\n', Enumerable.Range(0, 5000).Select(i => $"old {i}"));
        var after = string.Join('\n', Enumerable.Range(0, 5000).Select(i => $"new {i}"));

        var lines = TestParts.Diff.Render(before, after).Split('\n');

        Assert.Equal(10_000, lines.Length);
        Assert.Equal("- old 0", lines[0]);
        Assert.Equal("+ new 4999", lines[^1]);
    }
}