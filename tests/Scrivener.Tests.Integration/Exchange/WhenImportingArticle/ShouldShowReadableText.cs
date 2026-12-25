using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Exchange.WhenImportingArticle;

public sealed class ShouldShowReadableText : ArticleViewTestBase
{
    [Test]
    public async Task WithLinksCalloutsAndTasks()
    {
        var (ala, borys, place) = ImportAll();
        var text = Read(ala).PlainText;

        await Assert.That(text).Contains("Sails with Borys to the gród, see Gród Żmijowy and [[Nobody]].\nPlain Borys and ![[Borys]].");
        await Assert.That(text).Contains("\nMatters *to* the plot ł\nBeware of old Borys\nContent ść\nNote\nNo title ł\n☐ ask Borys\n☑ done\n".Replace("*", "", StringComparison.Ordinal));
        await Assert.That(text).Contains("\nLIST FROM [[Borys]]\n\n  WHERE *x*\n| [[Borys]] | b |\n[[Borys]] <!-- [[Borys]] -->");
        await Assert.That(text).DoesNotContain("```");
        var links = Read(ala).Paragraphs.SelectMany(p => p.Runs).Where(r => r.Style.Link is not null).Select(r => (r.Text, r.Style.Link)).ToList();
        await Assert.That(links).Contains(("the gród", "scrivlnk://" + place));
        await Assert.That(links).Contains(("old Borys", "scrivlnk://" + borys));
        await Assert.That(Read(ala).Paragraphs.Count(p => p.IsQuote)).IsEqualTo(4);
        await Assert.That((Status(ala).State, Status(ala).IsOutdated)).IsEqualTo((LinkState.Synced, false));
        await Assert.That(TestParts.Integrity.Run(Opened)).IsEmpty();
    }
}