using Scrivener.Tests.Common.Project.Services;
using Scrivener.Tests.Integration.Exchange;

namespace Scrivener.Tests.Integration.Synchronization.WhenPushingReadableArticle;

public sealed class ShouldRestoreWikiSyntax : ArticleViewTestBase
{
    [Theory]
    [InlineData("Sails", "Żegluje", "Sails", "Żegluje")]
    [InlineData("[the gród]", "[the city]", "|the gród", "|the city")]
    [InlineData("**Beware of**", "**Watch out for**", "Beware of", "Watch out for")]
    [InlineData("**Matters", "**Really matters", "#### Matters *to* **the plot ł**", "#### Really matters ***to*** the plot ł")]
    [InlineData("☐ ask", "☑ question", "[ ] ask", "[x] question")]
    [InlineData("LIST FROM", "TABLE FROM", "LIST FROM", "TABLE FROM")]
    [InlineData("No title ł", "With a title ł", "No title ł", "With a title ł")]
    public void OfEditedParagraph(string shown, string changed, string source, string expected)
    {
        var id = ImportAll().Ala;
        Edit(id, text =>
        {
            Assert.Contains(shown, text, StringComparison.Ordinal);
            return text.Replace(shown, changed, StringComparison.Ordinal);
        });

        var result = Pushed(id);

        var wanted = Text.ReplaceLineEndings("\n").Replace(source, expected, StringComparison.Ordinal);
        Assert.Equal(wanted.Replace("***to***", "*to*", StringComparison.Ordinal), result.Replace("***to***", "*to*", StringComparison.Ordinal));
    }

    /// <summary>In a table, unchanged rows and the alignment stay, and the link text has a backslash before the pipe.</summary>
    [Fact]
    public void OnlyInEditedTableRow()
    {
        const string table = "|Who|Where|\n|:--|--:|\n|[[Borys\\|he]]|[[Gród Żmijowy#Gate\\|gród]]|\n|[[Nobody]]|nowhere|\n";
        Write(Ala, table);
        var (id, borys, _) = ImportAll();
        Assert.Contains("\nhe\tgród\n", Read(id).PlainText + "\n", StringComparison.Ordinal);
        Edit(id, text => text.Replace("nowhere", $"[at his place](scrivlnk://{borys})", StringComparison.Ordinal));
        Assert.Equal(table.Replace("|[[Nobody]]|nowhere|", "| [[Nobody]] | [[Borys\\|at his place]] |", StringComparison.Ordinal), Pushed(id));

        Edit(id, text => text.Replace("[gród]", "[city]", StringComparison.Ordinal));
        Assert.Contains("| [[Borys\\|he]] | [[Gród Żmijowy#Gate\\|city]] |\n", Pushed(id), StringComparison.Ordinal);
    }

    [Fact]
    public void OfNewLinks()
    {
        var (ala, borys, place) = ImportAll();
        Edit(ala, text => text + $"\n\nNew [Borys](scrivlnk://{borys}), [friend](scrivlnk://{borys}), [city](scrivlnk://{place}) and [scene](scrivlnk://{TestProject.Scene1}).");

        Assert.EndsWith(
            $"\n\nNew [[Borys]], [[Borys|friend]], [[Gród Żmijowy|city]] and [scene](scrivlnk://{TestProject.Scene1}).", Pushed(ala).TrimEnd(), StringComparison.Ordinal);
    }
}