using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Synchronization.WhenPushing;

public sealed class ForChangedDocument : WikiExchangeTestBase
{
    [Test]
    public async Task ShowsPreviewThenChangesOnlyEditedParagraph()
    {
        var id = await Imported();
        var original = Store.Read(Ala).Unlinked;
        await EditDocument(id, "Drugi wiersz", "Corrected line");
        await Assert.That(State(id)).IsEqualTo(LinkState.Push);
        var before = State();

        var preview = Sync.Push(Opened, Store, id, PushStep.Preview, OtherSideChanges.Protect);
        await Assert.That(preview.Outcome).Contains("nothing was written");
        await Assert.That(preview.Difference).Contains("[-Drugi wiersz-]{+Corrected line+}");
        await Assert.That(State()).IsEquivalentTo(before);

        var saved = Sync.Push(Opened, Store, id, PushStep.Write, OtherSideChanges.Protect);
        await Assert.That(saved.Difference).IsEqualTo(preview.Difference);
        // The rest of the file, with its hard line break and asterisks, stays character for character; the corrected paragraph loses its trailing spaces.
        await Assert.That(Store.Read(Ala).Unlinked).IsEqualTo(original.Replace("Drugi wiersz tego samego akapitu.  ", "Corrected line tego samego akapitu.", StringComparison.Ordinal));
        await Assert.That(State(id)).IsEqualTo(LinkState.Synced);

        Writer.UndoLast(Opened);
        await Assert.That(State()).IsEquivalentTo(before);
    }

    [Test]
    public async Task ChangesOnlyEditedFields()
    {
        var id = await Imported();
        var original = Store.Read(Ala).Unlinked;
        var editor = Editor;
        editor.SetSynopsis(Opened, id, "New: synopsis");
        editor.RemoveKeywords(Opened, id, ["postać"]);

        Sync.Push(Opened, Store, id, PushStep.Write, OtherSideChanges.Protect);

        var article = Store.Read(Ala);
        await Assert.That((article.Summary, article.Title)).IsEqualTo(("New: synopsis", "Ala z Przystani"));
        await Assert.That(article.Tags).IsEquivalentTo(["rzeka/przewoźnicy"], CollectionOrdering.Matching);
        await Assert.That(article.Unlinked).Contains("# komentarz użytkownika\naliases:\n  - Alka\nrok: 0123\n");
        await Assert.That(article.Body.Insert(0, "---\n")).IsEqualTo(original[original.IndexOf("---\n#", StringComparison.Ordinal)..]);
        await Assert.That(State(id)).IsEqualTo(LinkState.Synced);
    }
}