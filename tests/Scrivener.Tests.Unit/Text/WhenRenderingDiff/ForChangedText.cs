using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Unit.Text.WhenRenderingDiff;

public sealed class ForChangedText
{
    [Test]
    [Arguments("Żółw", "Żółw", "")]
    [Arguments("", "new", "+ new")]
    [Arguments("old", "", "- old")]
    [Arguments("Ala has the żółty cat.", "Ala has the źrebak and cat.", "~ Ala has the [-żółty-]{+źrebak and+} cat.")]
    [Arguments("Ala has a cat", "Ala has a cat.", "~ Ala has a cat{+.+}")]
    [Arguments("One two three. Four pięć.", "One two three.\nFour pięć.", "~ One two three.[- -]{+¶+}Four pięć.")]
    [Arguments("Borys sleeps under a tree.", "Nobody knows anything, źdźbło!", "- Borys sleeps under a tree.\n+ Nobody knows anything, źdźbło!")]
    [Arguments("a\nb\nc\nd\ne\nf", "a\nb\nc\nd\ne\nnew", "  … unchanged paragraphs: 4\n  e\n- f\n+ new")]
    [Arguments("x\nb\nc\nd\nx", "b\nc\nd\ny", "- x\n  b\n  … unchanged paragraphs: 1\n  d\n- x\n+ y")]
    public async Task ShowsWhatChanged(string before, string after, string expected) =>
        await Assert.That(TestParts.Diff.Render(before, after)).IsEqualTo(expected);

    [Test]
    public async Task ShowsHugeRewriteWhole()
    {
        var before = string.Join('\n', Enumerable.Range(0, 5000).Select(i => $"old {i}"));
        var after = string.Join('\n', Enumerable.Range(0, 5000).Select(i => $"new {i}"));

        var lines = TestParts.Diff.Render(before, after).Split('\n');

        await Assert.That(lines.Length).IsEqualTo(10_000);
        await Assert.That(lines[0]).IsEqualTo("- old 0");
        await Assert.That(lines[^1]).IsEqualTo("+ new 4999");
    }
}