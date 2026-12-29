namespace Scrivener.Tests.Unit.Rtf.WhenEditingText;

public sealed class ForWords : RtfEditingTestBase
{
    [Test]
    [Arguments(@"{\f0\b0 one two three}", "two", "2", @"{\f0\b0 one 2 three}")]
    [Arguments(@"{one }{\b1 two}{ three}", "one two three", "one 2 three", @"{one }{\b1 2}{ three}")]
    [Arguments(@"{one }{\b1 two}{ three}", "one two three", "1 two 3", @"{1 }{\b1 two}{ 3}")]
    [Arguments(@"{one }{\i1 two}{ three}", "two ", "", @"{one }{\i1 }{three}")]
    [Arguments(@"{one\tab two\line three}", "two\nthree", "2\nthree", @"{one\tab 2\line three}")]
    [Arguments(@"{say \{x\} \\ y}", "x", "{\\}", @"{say \{\{\\\}\} \\ y}")]
    public async Task ChangesOnlyTheOnesThatDiffer(string body, string find, string replace, string expected) =>
        await Assert.That(Edit(body, find, replace)).IsEqualTo(expected);

    /// <summary>The code of a character includes its fallback, and a control word without a delimiter must not swallow the new text.</summary>
    [Test]
    [Arguments(@"{Tre\uc1\u347\'9C\u263\'E6 x}", "Treść", "Tre", @"{Tre x}")]
    [Arguments(@"{\uc1\u347\'9Cnieg}", "śnieg", "7 zim", @"{\uc1 7 zim}")]
    [Arguments(@"{\b0\u347\'9C1 x}", "ś1", "a1", @"{\b0 a1 x}")]
    [Arguments(@"{\uc1 lod}", "lod", "lód", @"{\uc1 l\u243\'3Fd}")]
    [Arguments(@"{\uc0 lod}", "lod", "lód🙂", @"{\uc0 l\u243 d\u55357 \u56898 }")]
    [Arguments(@"{a \emdash b}", "a —", "a -", @"{a -b}")]
    public async Task KeepsCodesWhole(string body, string find, string replace, string expected)
    {
        var edited = Edit(body, find, replace);

        await Assert.That(Parse(edited).PlainText).IsEqualTo(Parse(body).PlainText.Replace(find, replace, StringComparison.Ordinal));
        await Assert.That(Parse(edited).PlainText).IsEqualTo(Parse(expected).PlainText);
    }

    [Test]
    public async Task SameText_ChangesNothing() => await Assert.That(Edit(@"{one}", "one", "one")).IsEqualTo(@"{one}");

    [Test]
    [Arguments("four", "does not occur")]
    [Arguments("One", "does not occur")]
    [Arguments("**one**", "does not occur")]
    [Arguments("o", "more than once")]
    [Arguments(" ", "Give the passage")]
    public async Task UnclearPassage_IsRefused(string find, string expected) => await Assert.That(Refusal("{one two}", find, "x")).Contains(expected);

    [Test]
    [Arguments(@"{one }{\b1 two}")]
    [Arguments(@"{one }{\ul two}")]
    [Arguments(@"{one }{\f1 two}")]
    [Arguments(@"{one }{\cf1 two}")]
    [Arguments(@"{one }{\fs36 two}")]
    [Arguments(@"{one }{\super two}")]
    public async Task WordsWithDifferentFormatting_AreNotReplacedTogether(string body) =>
        await Assert.That(Refusal(body, "one two", "three")).Contains("The words “one two” have more than one formatting");
}