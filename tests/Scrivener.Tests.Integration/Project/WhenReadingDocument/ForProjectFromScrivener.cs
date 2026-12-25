using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project.WhenReadingDocument;

public sealed class ForProjectFromScrivener : ProjectTestBase
{
    [Test]
    public async Task Content_IsDecodedExactly()
    {
        var project = Fixture.Open();
        var text = project.ReadContent(project.Find(TestProject.Scene1)).PlainText;

        await Assert.That(text).StartsWith("Zażółć gęślą jaźń. Ala wypłynęła żółtą łodzią z Przystani Żółw, a Wisłoka szumiała cicho.");
        await Assert.That(text).Contains("„Nie wracaj przed zmierzchem” — powiedział Borys… Cena biletu: 12,50 € albo 3 grosze.");
        await Assert.That(text).Contains("ZAŻÓŁĆ GĘŚLĄ JAŹŃ. Znaki spoza polskiego: Ñandú, Straße, Привет, 日本語, 🙂.");
    }

    [Test]
    public async Task Markdown_HasFormattingLinksAndNotes()
    {
        var project = Fixture.Open();
        var scene1 = project.Find(TestProject.Scene1);
        var scene2 = project.Find(TestProject.Scene2);
        var scene3 = project.Find(TestProject.Scene3);

        var markdown = project.ReadContent(scene1).ToMarkdown(project.ReadComments(scene1));
        await Assert.That(markdown).Contains("*gęślą jaźń*");
        await Assert.That(markdown).Contains("**łodzią**");
        await Assert.That(markdown).Contains("[Gród](scrivlnk://8F400E8E-8CA0-4242-BDDF-41C785D81DAC)");
        await Assert.That(markdown).Contains("Żmijowy.[^1]");
        await Assert.That(markdown).EndsWith("[^1]: Footnote: Przypis ąę: zmyślony.");

        markdown = project.ReadContent(scene2).ToMarkdown(project.ReadComments(scene2));
        await Assert.That(markdown).Contains("[przykładowa strona](https://example.com/ąę)");
        await Assert.That(markdown).EndsWith("[Annotation: Adnotacja ółć]");

        markdown = project.ReadContent(scene3).ToMarkdown(project.ReadComments(scene3));
        await Assert.That(markdown).EndsWith("[^1]: Comment: Komentarz źdźbło.");
        await Assert.That(markdown).Contains("\n\nAkapit z wcięciem");
    }
}