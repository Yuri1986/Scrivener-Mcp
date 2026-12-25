using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenEditingKeywords;

public sealed class ForNewAndKnownKeywords : ProjectEditorTestBase
{
    [Fact]
    public void AddsDefinesAndRemoves()
    {
        var result = Editor.AddKeywords(Opened, TestProject.Scene3A, ["ŻEGLARSTWO", "new <trope> & \"quotes ł\"", "new <trope> & \"quotes ł\""]);

        Assert.Equal(["new <trope> & \"quotes ł\""], result.CreatedKeywords);
        var item = Opened.Find(TestProject.Scene3A);
        Assert.Equal(["retrospekcja", "Łódź Ćma", "żeglarstwo", "new <trope> & \"quotes ł\""], Opened.Definitions.KeywordsOf(item));
        Assert.Equal("5", Opened.Definitions.Keywords[0].Id);
        Assert.Contains("<Title>new &lt;trope&gt; &amp; &quot;quotes ł&quot;</Title>", File.ReadAllText(Fixture.ScrivxPath), StringComparison.Ordinal);

        Editor.RemoveKeywords(Opened, TestProject.Scene3A, ["Retrospekcja", "łódź ćma", "żeglarstwo", "new <trope> & \"quotes ł\""]);
        Assert.Empty(Opened.Find(TestProject.Scene3A).KeywordIds);
        Assert.Equal(5, Opened.Definitions.Keywords.Count);
        Assert.Throws<ScrivenerException>(() => Editor.RemoveKeywords(Opened, TestProject.Scene3A, ["żeglarstwo"]));

        // An item with bookmarks: Keywords comes before Bookmarks, as in Scrivener.
        Editor.AddKeywords(Opened, "Miejsce: Gród Żmijowy", ["żeglarstwo"]);
        Assert.Matches(@"</Keywords>\s*<Bookmarks>", string.Join('\n', Scrivx()));
    }
}