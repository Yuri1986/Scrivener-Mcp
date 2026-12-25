using Scrivener.Core.Rtf.Models;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Rtf.WhenReadingRtf;

public sealed class ForFilesSavedByScrivener
{
    /// <summary>A document from Scrivener 3.1.6 with a heading, lists and a quote.</summary>
    [Test]
    public async Task ReadsHeadingsAndLists()
    {
        var document = TestParts.Rtf.Read(File.ReadAllBytes(Path.Combine(TestProject.FixturesDirectory, "style", "content.rtf")));

        await Assert.That(document.ToMarkdown()).IsEqualTo("""
            # Świt na przystani

            Borys rozłożył na pomoście wszystko, co zabrał z domu.

            - latarnia z żółtym szkłem
            - zwój liny

            Plan był prosty i miał dwa kroki.

            1. odcumować łódź
            2. płynąć w stronę świateł

            Kto płynie nocą, ten słyszy własne myśli.

            Ala uśmiechnęła się i schowała mapę.
            """.ReplaceLineEndings("\n"));
        await Assert.That(document.PlainText).Contains("domu.\nlatarnia");
    }

    /// <summary>A quote is recognized only through content.styles and the project's styles.xml.</summary>
    [Test]
    public async Task ReadsBlockQuoteThroughProjectStyles()
    {
        var directory = Path.Combine(TestProject.FixturesDirectory, "style");
        var ids = StyleSheet.ParseIds(File.ReadAllBytes(Path.Combine(directory, "content.styles")));
        using var files = new TestProject();
        var styles = files.Open().Styles;

        var markdown = TestParts.Rtf.Read(File.ReadAllBytes(Path.Combine(directory, "content.rtf")), styles.Resolver(ids)).ToMarkdown();

        await Assert.That(markdown).Contains("\n\n> Kto płynie nocą, ten słyszy własne myśli.\n\nAla");
    }

    /// <summary>Files saved by Scrivener: a style opened at the end of the previous paragraph, a table, an image and both code styles.</summary>
    [Test]
    [Arguments("article", "# Nagłówek\n\n> [!note] Callout\n>\n> Treść calloutu ^blok-1\n\n%% komentarz")]
    [Arguments("elements", " – `tym` – w swoim środku.\n\n```\nPierwsze zdanie Code Block.\n\nDrugie zdanie Code Block.\n```\n\n| Sprawdzenie jeden | Sprawdzenie **bold** dwa |\n| --- | --- |\n| Sprawdzenie trzy | Sprawdzenie cztery |\n\n![image]\n\nZwykłe zdanie")]
    public async Task ReadsStylesTablesImagesAndCode(string name, string expected)
    {
        var directory = Path.Combine(TestProject.FixturesDirectory, "style", "saved");
        using var files = new TestProject();
        var ids = StyleSheet.ParseIds(File.ReadAllBytes(Path.Combine(directory, name + ".styles")));

        var markdown = TestParts.Rtf.Read(File.ReadAllBytes(Path.Combine(directory, name + ".rtf")), files.Open().Styles.Resolver(ids)).ToMarkdown();

        await Assert.That(markdown).Contains(expected);
    }
}