using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Synchronization.WhenPushing;

public sealed class ForChangedDocument : WikiExchangeTestBase
{
    [Fact]
    public void ShowsPreviewThenChangesOnlyEditedParagraph()
    {
        var id = Imported();
        var original = Store.Read(Ala).Unlinked;
        EditDocument(id, "Drugi wiersz", "Corrected line");
        Assert.Equal(LinkState.Push, State(id));
        var before = State();

        var preview = Sync.Push(Opened, Store, id, PushStep.Preview, OtherSideChanges.Protect);
        Assert.Contains("nothing was written", preview.Outcome, StringComparison.Ordinal);
        Assert.Contains("[-Drugi wiersz-]{+Corrected line+}", preview.Difference, StringComparison.Ordinal);
        Assert.Equal(before, State());

        var saved = Sync.Push(Opened, Store, id, PushStep.Write, OtherSideChanges.Protect);
        Assert.Equal(preview.Difference, saved.Difference);
        // The rest of the file, with its hard line break and asterisks, stays character for character; the corrected paragraph loses its trailing spaces.
        Assert.Equal(original.Replace("Drugi wiersz tego samego akapitu.  ", "Corrected line tego samego akapitu.", StringComparison.Ordinal), Store.Read(Ala).Unlinked);
        Assert.Equal(LinkState.Synced, State(id));

        Writer.UndoLast(Opened);
        Assert.Equal(before, State());
    }

    [Fact]
    public void ChangesOnlyEditedFields()
    {
        var id = Imported();
        var original = Store.Read(Ala).Unlinked;
        var editor = Editor;
        editor.SetSynopsis(Opened, id, "New: synopsis");
        editor.RemoveKeywords(Opened, id, ["postać"]);

        Sync.Push(Opened, Store, id, PushStep.Write, OtherSideChanges.Protect);

        var article = Store.Read(Ala);
        Assert.Equal(("New: synopsis", "Ala z Przystani"), (article.Summary, article.Title));
        Assert.Equal(["rzeka/przewoźnicy"], article.Tags);
        Assert.Contains("# komentarz użytkownika\naliases:\n  - Alka\nrok: 0123\n", article.Unlinked, StringComparison.Ordinal);
        Assert.Equal(original[original.IndexOf("---\n#", StringComparison.Ordinal)..], article.Body.Insert(0, "---\n"));
        Assert.Equal(LinkState.Synced, State(id));
    }
}