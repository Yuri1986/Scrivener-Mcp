namespace Scrivener.Tests.Unit.Rtf.WhenEditingText;

public sealed class ForParagraphs : RtfEditingTestBase
{
    [Test]
    [Arguments(@"{one}\par{two}\par{three}", "two\nthree", "three", @"{one}\par{}{three}")]
    [Arguments(@"{one}\par{two}\par{three}", "one\ntwo", "one", @"{one}{}\par{three}")]
    [Arguments(@"{one}{ }\par{two}", "one\ntwo", "one two", @"{one two}")]
    [Arguments(@"{one two}", "one two", "one\ntwo", @"{one\par two}")]
    [Arguments(@"{one}\par{two}", "one", "one\nnew", @"{one\par new}\par{two}")]
    [Arguments(@"{one}\par{two}", "two", "new\ntwo", @"{one}\par{new\par two}")]
    public async Task AddsRemovesAndJoinsThem(string body, string find, string replace, string expected) =>
        await Assert.That(Parse(Edit(body, find, replace)).PlainText).IsEqualTo(Parse(expected).PlainText);

    /// <summary>Authors separate paragraphs with an empty one or start them with a tab; a new one should look the same.</summary>
    [Test]
    [Arguments(@"{one}\par\par{two}\par\par{three}", "one\n\ntwo\n\nnew\n\nthree")]
    [Arguments(@"{one}\par{\tab two}\par{\tab three}", "one\n\ttwo\n\tnew\n\tthree")]
    public async Task NewOne_IsSeparatedLikeTheOthers(string body, string expected) =>
        await Assert.That(Parse(Edit(body, "two", "two\nnew")).PlainText).IsEqualTo(expected);

    [Test]
    public async Task RemovedOne_LeavesTheIndentOfTheNext() =>
        await Assert.That(Parse(Edit(@"{one}\par{two}\par{\tab three}", "two\nthree", "three")).PlainText).IsEqualTo("one\n\tthree");

    /// <summary>In RTF the layout of a paragraph is the one in effect at its end.</summary>
    [Test]
    public async Task RemovedOne_TakesItsLayoutWithIt() =>
        await Assert.That(Edit(@"\pard one\par\pard\qc two\par\pard three", "one\ntwo", "one")).IsEqualTo(@"\pard one\par\pard\qc \pard three");

    [Test]
    [Arguments(@"\pard one\par\pard\qc two", "one\ntwo", "one two", "different layout")]
    [Arguments(@"\pard one\par\pard\qc two", "one\ntwo", "one", "different layout")]
    [Arguments(@"\pard\ls1{\listtext 1.}one\par{\listtext 2.}two", "one\ntwo", "one", "list items")]
    [Arguments(@"\pard\ls1{\listtext 1.}one\par{\listtext 2.}two", "one", "one\nnew", "lists")]
    [Arguments(@"\trowd\pard\intbl{one}\cell{two}\cell\row\pard x", "one\ttwo", "one two", "table cell")]
    [Arguments(@"\trowd\pard\intbl{one}\cell{two}\cell\row\pard x", "one", "one\nnew", "tables")]
    public async Task UnclearLayout_IsRefused(string body, string find, string replace, string expected) =>
        await Assert.That(Refusal(body, find, replace)).Contains(expected);

    [Test]
    public async Task WordInTableOrList_IsReplaced()
    {
        await Assert.That(Edit(@"\trowd\pard\intbl{one}\cell{two}\cell\row\pard x", "two", "2")).IsEqualTo(@"\trowd\pard\intbl{one}\cell{2}\cell\row\pard x");
        await Assert.That(Edit(@"\pard\ls1{\listtext 1.}one\par x", "one", "new")).IsEqualTo(@"\pard\ls1{\listtext 1.}new\par x");
    }
}