using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenUpdatingSearchIndex;

public sealed class ForIndexRewrittenByScrivener : SearchIndexTestBase
{
    [Fact]
    public void UndoKeepsItsOtherChanges()
    {
        var old = Opened.ReadSynopsis(Opened.Find(TestProject.Scene2));
        Editor.SetSynopsis(Opened, TestProject.Scene2, "new");
        File.WriteAllText(IndexPath, File.ReadAllText(IndexPath).Replace("Opis zmyślonego grodu.", "Change by Scrivener", StringComparison.Ordinal));

        Writer.UndoLast(Opened);

        Assert.Equal(old, Entry(TestProject.Scene2)!.Element("Synopsis")!.Value);
        Assert.Contains("Change by Scrivener", File.ReadAllText(IndexPath), StringComparison.Ordinal);
    }
}