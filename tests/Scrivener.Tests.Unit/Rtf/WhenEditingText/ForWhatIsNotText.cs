namespace Scrivener.Tests.Unit.Rtf.WhenEditingText;

/// <summary>Links, comments, footnotes, images and Scrivener's markers have to survive, or the edit is refused.</summary>
public sealed class ForWhatIsNotText : RtfEditingTestBase
{
    private const string Noted = @"{one }{\field{\*\fldinst HYPERLINK ""scrivcmt://A""}{\fldrslt two}}";
    private const string Image = @"{one }{\*\shppict{\pict\pngblip 89504e47}}{ two}";
    private const string Annotated = @"{one \{\\Scrv_annot \\text=two\\end_Scrv_annot\} three}";
    private const string Heading = @"{<$Scr_Ps::0><$Scr_H::1>one<!$Scr_H::1><!$Scr_Ps::0>}\par{two}";

    [Test]
    [Arguments(Noted + "{ three}", "one two three", "1 two 3", @"{1 }{\field{\*\fldinst HYPERLINK ""scrivcmt://A""}{\fldrslt two}}{ 3}")]
    [Arguments(Noted + "{ three}", "two", "2", @"{one }{\field{\*\fldinst HYPERLINK ""scrivcmt://A""}{\fldrslt 2}}{ three}")]
    [Arguments(Image, "two", "2", @"{one }{\*\shppict{\pict\pngblip 89504e47}}{ 2}")]
    [Arguments(Annotated, "two", "2", @"{one \{\\Scrv_annot \\text=2\\end_Scrv_annot\} three}")]
    [Arguments(Heading, "one", "1 new", @"{<$Scr_Ps::0><$Scr_H::1>1 new<!$Scr_H::1><!$Scr_Ps::0>}\par{two}")]
    public async Task StaysAroundTheNewText(string body, string find, string replace, string expected) =>
        await Assert.That(Edit(body, find, replace)).IsEqualTo(expected);

    [Test]
    [Arguments(Noted + "{ three}", "two", "", "all the text of a link")]
    [Arguments(Noted + "{ three}", "one two", "new", "partly a link")]
    [Arguments(Noted, "two", "two and more", "become part of a link")]
    [Arguments(Image, "one  two", "new", "remove an image")]
    [Arguments(Annotated, "two", "", "all the text of a link")]
    [Arguments(Annotated, "one two three", "new", "boundary of a style or annotation")]
    [Arguments(Heading, "one\ntwo", "one two", "different style")]
    [Arguments("{one}", "one", "<$Scr_Ps::0>", "annotation")]
    [Arguments(@"{one \{\\Scrv_new two}", "one", "1", "does not know")]
    [Arguments(@"{one {\bin2 ab} two}", "one", "1", "binary data")]
    public async Task IsNeverLost(string body, string find, string replace, string expected) =>
        await Assert.That(Refusal(body, find, replace)).Contains(expected);

    [Test]
    public async Task NewParagraphAfterFootnote_StaysOutsideIt()
    {
        var edited = Edit(Noted + @"\par{three}", "two", "two\nnew");

        await Assert.That(Parse(edited).ToMarkdown()).IsEqualTo("one two\n\nnew\n\nthree");
        await Assert.That(edited).IsEqualTo(Noted + @"\par{new\par three}");
    }

    [Test]
    public async Task NewParagraphAfterHeading_IsNotHeading() =>
        await Assert.That(Parse(Edit(Heading, "one", "one\nnew")).ToMarkdown()).IsEqualTo("# one\n\nnew\n\ntwo");
}