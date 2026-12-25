using Scrivener.Tests.Common.Project.Services;
using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Synchronization.WhenReadingLinkStatus;

public sealed class ForPolishMarkersOfEarlierVersions : WikiExchangeTestBase
{
    [Test]
    [Arguments(TestProject.Scene1, "Footnote: ", "Przypis: ", "zmierzchem")]
    [Arguments(TestProject.Scene2, "[Annotation: ", "[Adnotacja: ", "strona")]
    [Arguments(TestProject.Scene3, "Comment: ", "Komentarz: ", "Akapit")]
    public async Task AreNotAChange(string source, string marker, string polish, string word)
    {
        var id = Opened.Find("Nowy dokument ą").Id;
        foreach (var file in Directory.EnumerateFiles(Fixture.DataFile(source, ""), "content.*"))
        {
            File.Copy(file, Fixture.DataFile(id, Path.GetFileName(file)), overwrite: true);
        }

        var path = Exchange.Export(Opened, Store, id, "Exported").WikiPath;
        var hash = Store.Read(path).SyncHash;
        var journal = Directory.EnumerateFiles(Options.BackupDirectory!, "changelog.jsonl", SearchOption.AllDirectories).Single();
        foreach (var file in new[] { Article(path), journal })
        {
            var text = File.ReadAllText(file);
            await Assert.That(text).Contains(marker);
            File.WriteAllText(file, text.Replace(marker, polish, StringComparison.Ordinal));
        }

        foreach (var file in new[] { Article(path), journal })
        {
            File.WriteAllText(file, File.ReadAllText(file).Replace(hash, Store.Read(path).SyncHash, StringComparison.Ordinal));
        }

        await Assert.That(State(id)).IsEqualTo(LinkState.Synced);

        var before = Store.Read(path).Unlinked;
        await EditDocument(id, word, "changed");
        await Assert.That(State(id)).IsEqualTo(LinkState.Push);
        Sync.Push(Opened, Store, id, PushStep.Write, OtherSideChanges.Protect);

        // Paragraphs that the author has not changed keep the old marker.
        var after = Store.Read(path).Unlinked;
        await Assert.That(after).Contains("changed");
        await Assert.That(after.Replace("changed", word, StringComparison.Ordinal)).IsEqualTo(before);
        await Assert.That(State(id)).IsEqualTo(LinkState.Synced);
    }
}