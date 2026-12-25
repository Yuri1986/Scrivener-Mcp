using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenUpdatingSearchIndex;

public sealed class ForIndexRewrittenByScrivener : SearchIndexTestBase
{
    [Test]
    public async Task UndoKeepsItsOtherChanges()
    {
        var old = Opened.ReadSynopsis(Opened.Find(TestProject.Scene2));
        Editor.SetSynopsis(Opened, TestProject.Scene2, "new");
        File.WriteAllText(IndexPath, File.ReadAllText(IndexPath).Replace("Opis zmyślonego grodu.", "Change by Scrivener", StringComparison.Ordinal));

        Writer.UndoLast(Opened);

        await Assert.That(Entry(TestProject.Scene2)!.Element("Synopsis")!.Value).IsEqualTo(old);
        await Assert.That(File.ReadAllText(IndexPath)).Contains("Change by Scrivener");
    }
}