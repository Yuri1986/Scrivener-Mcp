using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenUpdatingSearchIndex;

public sealed class ForMetadataEdits : SearchIndexTestBase
{
    [Fact]
    public void ChangesOnlySynopsisLines()
    {
        var before = File.ReadAllText(IndexPath);
        Editor.SetSynopsis(Opened, TestProject.Scene2, "Line \"ż\" & <b>\nsecond");

        Assert.Equal(
            before.Replace(
                "<Synopsis>Nowa synopsa: Borys wraca nad Wisłokę. Źrebię ucieka.</Synopsis>",
                "<Synopsis>Line &quot;ż&quot; &amp; &lt;b&gt;\nsecond</Synopsis>", StringComparison.Ordinal),
            File.ReadAllText(IndexPath));

        Editor.SetSynopsis(Opened, TestProject.Scene2, "");
        Assert.Null(Entry(TestProject.Scene2)!.Element("Synopsis"));
    }

    [Fact]
    public void KeepsScrivenersElementOrder()
    {
        Editor.AppendNote(Opened, TestProject.Scene3A, "source ź", null);
        Editor.SetCustomMetadata(Opened, TestProject.Scene3A, "Pora dnia", "świt");
        Editor.SetCustomMetadata(Opened, TestProject.Scene3A, "Gotowe", "yes");
        Editor.SetSynopsis(Opened, TestProject.Scene3A, "s");

        var entry = Entry(TestProject.Scene3A)!;
        Assert.Equal(["Title", "Synopsis", "Text", "CustomMetaData", "Notes"], entry.Elements().Select(e => e.Name.LocalName));
        Assert.Equal("Yes 1", entry.Element("CustomMetaData")!.Value);
        Assert.EndsWith("source ź", entry.Element("Notes")!.Value, StringComparison.Ordinal);
    }
}