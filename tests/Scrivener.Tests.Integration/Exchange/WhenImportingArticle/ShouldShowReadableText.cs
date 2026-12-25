using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Exchange.WhenImportingArticle;

public sealed class ShouldShowReadableText : ArticleViewTestBase
{
    [Fact]
    public void WithLinksCalloutsAndTasks()
    {
        var (ala, borys, place) = ImportAll();
        var text = Read(ala).PlainText;

        Assert.Contains("Sails with Borys to the gród, see Gród Żmijowy and [[Nobody]].\nPlain Borys and ![[Borys]].", text, StringComparison.Ordinal);
        Assert.Contains("\nMatters *to* the plot ł\nBeware of old Borys\nContent ść\nNote\nNo title ł\n☐ ask Borys\n☑ done\n".Replace("*", "", StringComparison.Ordinal), text, StringComparison.Ordinal);
        Assert.Contains("\nLIST FROM [[Borys]]\n\n  WHERE *x*\n| [[Borys]] | b |\n[[Borys]] <!-- [[Borys]] -->", text, StringComparison.Ordinal);
        Assert.DoesNotContain("```", text, StringComparison.Ordinal);
        var links = Read(ala).Paragraphs.SelectMany(p => p.Runs).Where(r => r.Style.Link is not null).Select(r => (r.Text, r.Style.Link)).ToList();
        Assert.Contains(("the gród", "scrivlnk://" + place), links);
        Assert.Contains(("old Borys", "scrivlnk://" + borys), links);
        Assert.Equal(4, Read(ala).Paragraphs.Count(p => p.IsQuote));
        Assert.Equal((LinkState.Synced, false), (Status(ala).State, Status(ala).IsOutdated));
        Assert.Empty(TestParts.Integrity.Run(Opened));
    }
}