using Scrivener.Tests.Common.Project.Services;
using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Synchronization.WhenPushingReadableArticle;

public sealed class ShouldRestoreWikiSyntax : ArticleViewTestBase
{
    [Test]
    [Arguments("Sails", "Żegluje", "Sails", "Żegluje")]
    [Arguments("[the gród]", "[the city]", "|the gród", "|the city")]
    [Arguments("**Beware of**", "**Watch out for**", "Beware of", "Watch out for")]
    [Arguments("**Matters", "**Really matters", "#### Matters *to* **the plot ł**", "#### Really matters ***to*** the plot ł")]
    [Arguments("☐ ask", "☑ question", "[ ] ask", "[x] question")]
    [Arguments("LIST FROM", "TABLE FROM", "LIST FROM", "TABLE FROM")]
    [Arguments("No title ł", "With a title ł", "No title ł", "With a title ł")]
    public async Task OfEditedParagraph(string shown, string changed, string source, string expected)
    {
        var id = ImportAll().Ala;
        var before = "";
        Edit(id, text =>
        {
            before = text;
            return text.Replace(shown, changed, StringComparison.Ordinal);
        });
        await Assert.That(before).Contains(shown);

        var result = await Pushed(id);

        var wanted = Text.ReplaceLineEndings("\n").Replace(source, expected, StringComparison.Ordinal);
        await Assert.That(result.Replace("***to***", "*to*", StringComparison.Ordinal)).IsEqualTo(wanted.Replace("***to***", "*to*", StringComparison.Ordinal));
    }

    /// <summary>In a table, unchanged rows and the alignment stay, and the link text has a backslash before the pipe.</summary>
    [Test]
    public async Task OnlyInEditedTableRow()
    {
        const string table = "|Who|Where|\n|:--|--:|\n|[[Borys\\|he]]|[[Gród Żmijowy#Gate\\|gród]]|\n|[[Nobody]]|nowhere|\n";
        Write(Ala, table);
        var (id, borys, _) = ImportAll();
        await Assert.That(Read(id).PlainText + "\n").Contains("\nhe\tgród\n");
        Edit(id, text => text.Replace("nowhere", $"[at his place](scrivlnk://{borys})", StringComparison.Ordinal));
        await Assert.That(await Pushed(id)).IsEqualTo(table.Replace("|[[Nobody]]|nowhere|", "| [[Nobody]] | [[Borys\\|at his place]] |", StringComparison.Ordinal));

        Edit(id, text => text.Replace("[gród]", "[city]", StringComparison.Ordinal));
        await Assert.That(await Pushed(id)).Contains("| [[Borys\\|he]] | [[Gród Żmijowy#Gate\\|city]] |\n");
    }

    [Test]
    public async Task OfStruckAndHighlightedText()
    {
        Write(Ala, "Sails ~~with [[Borys|him]]~~ to ==[[Gród Żmijowy#Gate|the gród]]== daily.\n");
        var id = ImportAll().Ala;
        await Assert.That(Read(id).PlainText).IsEqualTo("Sails with him to the gród daily.");
        await Assert.That((Status(id).State, Status(id).IsOutdated)).IsEqualTo((LinkState.Synced, false));

        Edit(id, text => text.Replace("daily", "~~daily~~ weekly", StringComparison.Ordinal));

        await Assert.That(await Pushed(id)).IsEqualTo("Sails ~~with~~ ~~[[Borys|him]]~~ to ==[[Gród Żmijowy#Gate|the gród]]== ~~daily~~ weekly.\n");
    }

    [Test]
    public async Task OfNewLinks()
    {
        var (ala, borys, place) = ImportAll();
        Edit(ala, text => text + $"\n\nNew [Borys](scrivlnk://{borys}), [friend](scrivlnk://{borys}), [city](scrivlnk://{place}) and [scene](scrivlnk://{TestProject.Scene1}).");

        await Assert.That((await Pushed(ala)).TrimEnd()).EndsWith($"\n\nNew [[Borys]], [[Borys|friend]], [[Gród Żmijowy|city]] and [scene](scrivlnk://{TestProject.Scene1}).");
    }
}