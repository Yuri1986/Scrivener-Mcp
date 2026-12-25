using Scrivener.Tests.Common.Project.Services;
using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Synchronization.WhenReadingLinkStatus;

public sealed class ForPolishMarkersOfEarlierVersions : WikiExchangeTestBase
{
    [Theory]
    [InlineData(TestProject.Scene1, "Footnote: ", "Przypis: ", "zmierzchem")]
    [InlineData(TestProject.Scene2, "[Annotation: ", "[Adnotacja: ", "strona")]
    [InlineData(TestProject.Scene3, "Comment: ", "Komentarz: ", "Akapit")]
    public void AreNotAChange(string source, string marker, string polish, string word)
    {
        var id = Opened.Find("Nowy dokument ą").Id;
        foreach (var file in Directory.EnumerateFiles(Fixture.DataFile(source, ""), "content.*"))
        {
            File.Copy(file, Fixture.DataFile(id, Path.GetFileName(file)), overwrite: true);
        }

        var path = Exchange.Export(Opened, Store, id, "Exported").WikiPath;
        var hash = Store.Read(path).SyncHash;
        var journal = Assert.Single(Directory.EnumerateFiles(Options.BackupDirectory!, "changelog.jsonl", SearchOption.AllDirectories));
        foreach (var file in new[] { Article(path), journal })
        {
            var text = File.ReadAllText(file);
            Assert.Contains(marker, text, StringComparison.Ordinal);
            File.WriteAllText(file, text.Replace(marker, polish, StringComparison.Ordinal));
        }

        foreach (var file in new[] { Article(path), journal })
        {
            File.WriteAllText(file, File.ReadAllText(file).Replace(hash, Store.Read(path).SyncHash, StringComparison.Ordinal));
        }

        Assert.Equal(LinkState.Synced, State(id));

        var before = Store.Read(path).Unlinked;
        EditDocument(id, word, "changed");
        Assert.Equal(LinkState.Push, State(id));
        Sync.Push(Opened, Store, id, PushStep.Write, OtherSideChanges.Protect);

        // Paragraphs that the author has not changed keep the old marker.
        var after = Store.Read(path).Unlinked;
        Assert.Contains("changed", after, StringComparison.Ordinal);
        Assert.Equal(before, after.Replace("changed", word, StringComparison.Ordinal));
        Assert.Equal(LinkState.Synced, State(id));
    }
}