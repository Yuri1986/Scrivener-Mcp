using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Writing.WhenEditingKeywords;

public sealed class ForNewAndKnownKeywords : ProjectEditorTestBase
{
    [Test]
    public async Task AddsDefinesAndRemoves()
    {
        var result = Editor.AddKeywords(Opened, TestProject.Scene3A, ["ŻEGLARSTWO", "new <trope> & \"quotes ł\"", "new <trope> & \"quotes ł\""]);

        await Assert.That(result.CreatedKeywords).IsEquivalentTo(["new <trope> & \"quotes ł\""], CollectionOrdering.Matching);
        var item = Opened.Find(TestProject.Scene3A);
        await Assert.That(Opened.Definitions.KeywordsOf(item)).IsEquivalentTo(["retrospekcja", "Łódź Ćma", "żeglarstwo", "new <trope> & \"quotes ł\""], CollectionOrdering.Matching);
        await Assert.That(Opened.Definitions.Keywords[0].Id).IsEqualTo("5");
        await Assert.That(File.ReadAllText(Fixture.ScrivxPath)).Contains("<Title>new &lt;trope&gt; &amp; &quot;quotes ł&quot;</Title>");

        Editor.RemoveKeywords(Opened, TestProject.Scene3A, ["Retrospekcja", "łódź ćma", "żeglarstwo", "new <trope> & \"quotes ł\""]);
        await Assert.That(Opened.Find(TestProject.Scene3A).KeywordIds).IsEmpty();
        await Assert.That(Opened.Definitions.Keywords.Count).IsEqualTo(5);
        Assert.Throws<ScrivenerException>(() => Editor.RemoveKeywords(Opened, TestProject.Scene3A, ["żeglarstwo"]));

        // An item with bookmarks: Keywords comes before Bookmarks, as in Scrivener.
        Editor.AddKeywords(Opened, "Miejsce: Gród Żmijowy", ["żeglarstwo"]);
        await Assert.That(string.Join('\n', Scrivx())).Matches(@"</Keywords>\s*<Bookmarks>");
    }
}