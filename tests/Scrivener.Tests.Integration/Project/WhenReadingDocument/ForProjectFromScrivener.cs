using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project.WhenReadingDocument;

public sealed class ForProjectFromScrivener : ProjectTestBase
{
    [Fact]
    public void Content_IsDecodedExactly()
    {
        var project = Fixture.Open();
        var text = project.ReadContent(project.Find(TestProject.Scene1)).PlainText;

        Assert.StartsWith("Zażółć gęślą jaźń. Ala wypłynęła żółtą łodzią z Przystani Żółw, a Wisłoka szumiała cicho.", text, StringComparison.Ordinal);
        Assert.Contains("„Nie wracaj przed zmierzchem” — powiedział Borys… Cena biletu: 12,50 € albo 3 grosze.", text, StringComparison.Ordinal);
        Assert.Contains("ZAŻÓŁĆ GĘŚLĄ JAŹŃ. Znaki spoza polskiego: Ñandú, Straße, Привет, 日本語, 🙂.", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Markdown_HasFormattingLinksAndNotes()
    {
        var project = Fixture.Open();
        var scene1 = project.Find(TestProject.Scene1);
        var scene2 = project.Find(TestProject.Scene2);
        var scene3 = project.Find(TestProject.Scene3);

        var markdown = project.ReadContent(scene1).ToMarkdown(project.ReadComments(scene1));
        Assert.Contains("*gęślą jaźń*", markdown, StringComparison.Ordinal);
        Assert.Contains("**łodzią**", markdown, StringComparison.Ordinal);
        Assert.Contains("[Gród](scrivlnk://8F400E8E-8CA0-4242-BDDF-41C785D81DAC)", markdown, StringComparison.Ordinal);
        Assert.Contains("Żmijowy.[^1]", markdown, StringComparison.Ordinal);
        Assert.EndsWith("[^1]: Footnote: Przypis ąę: zmyślony.", markdown, StringComparison.Ordinal);

        markdown = project.ReadContent(scene2).ToMarkdown(project.ReadComments(scene2));
        Assert.Contains("[przykładowa strona](https://example.com/ąę)", markdown, StringComparison.Ordinal);
        Assert.EndsWith("[Annotation: Adnotacja ółć]", markdown, StringComparison.Ordinal);

        markdown = project.ReadContent(scene3).ToMarkdown(project.ReadComments(scene3));
        Assert.EndsWith("[^1]: Comment: Komentarz źdźbło.", markdown, StringComparison.Ordinal);
        Assert.Contains("\n\nAkapit z wcięciem", markdown, StringComparison.Ordinal);
    }
}