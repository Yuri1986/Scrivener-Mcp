using Scrivener.Tests.Common.Project.Services;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Writing.WhenUpdatingSearchIndex;

public sealed class ForMetadataEdits : SearchIndexTestBase
{
    [Test]
    public async Task ChangesOnlySynopsisLines()
    {
        var before = File.ReadAllText(IndexPath);
        Editor.SetSynopsis(Opened, TestProject.Scene2, "Line \"ż\" & <b>\nsecond");

        await Assert.That(File.ReadAllText(IndexPath)).IsEqualTo(before.Replace(
                "<Synopsis>Nowa synopsa: Borys wraca nad Wisłokę. Źrebię ucieka.</Synopsis>",
                "<Synopsis>Line &quot;ż&quot; &amp; &lt;b&gt;\nsecond</Synopsis>", StringComparison.Ordinal));

        Editor.SetSynopsis(Opened, TestProject.Scene2, "");
        await Assert.That(Entry(TestProject.Scene2)!.Element("Synopsis")).IsNull();
    }

    [Test]
    public async Task KeepsScrivenersElementOrder()
    {
        Editor.AppendNote(Opened, TestProject.Scene3A, "source ź", null);
        Editor.SetCustomMetadata(Opened, TestProject.Scene3A, "Pora dnia", "świt");
        Editor.SetCustomMetadata(Opened, TestProject.Scene3A, "Gotowe", "yes");
        Editor.SetSynopsis(Opened, TestProject.Scene3A, "s");

        var entry = Entry(TestProject.Scene3A)!;
        await Assert.That(entry.Elements().Select(e => e.Name.LocalName)).IsEquivalentTo(["Title", "Synopsis", "Text", "CustomMetaData", "Notes"], CollectionOrdering.Matching);
        await Assert.That(entry.Element("CustomMetaData")!.Value).IsEqualTo("Yes 1");
        await Assert.That(entry.Element("Notes")!.Value).EndsWith("source ź");
    }
}