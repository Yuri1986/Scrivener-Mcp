using Scrivener.Core.Writing.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenEditingManuscript;

public sealed class ForSceneFromScrivener : ManuscriptTestBase
{
    [Test]
    public async Task ChangesOnlyTheWordsInTheFile()
    {
        var before = Rtf(Scene);

        Manuscript.Edit(Opened, Scene, "Ala wypłynęła żółtą łodzią", "Ola wypłynęła żółtą tratwą");

        var expected = before.Replace(". Ala wyp", ". Ola wyp", StringComparison.Ordinal)
            .Replace(@"\uc1\u322\'B3odzi\u261\'B9}", @"\uc1 tratw\u261\'3F}", StringComparison.Ordinal);
        await Assert.That(Rtf(Scene)).IsEqualTo(expected);
    }

    [Test]
    public async Task ReturnsChangedParagraphWithItsFormatting()
    {
        var result = Manuscript.Edit(Opened, Scene, "łodzią", "tratwą");

        await Assert.That(result.Before).StartsWith("Zażółć *gęślą jaźń*. Ala wypłynęła żółtą **łodzią**");
        await Assert.That(result.After).StartsWith("Zażółć *gęślą jaźń*. Ala wypłynęła żółtą **tratwą**");
        await Assert.That(result.After).DoesNotContain("Nie wracaj");
    }

    [Test]
    public async Task KeepsLinkFootnoteAndTheRestOfTheProject()
    {
        var before = State();
        var markdown = Reopened().ReadContent(Opened.Find(Scene)).ToMarkdown(Opened.ReadComments(Opened.Find(Scene)));

        Manuscript.Edit(Opened, Scene, "cicho", "głośno");

        var after = State();
        var changed = after.Where(f => before.GetValueOrDefault(f.Key) != f.Value).Select(f => Path.GetRelativePath(Fixture.DirectoryPath, f.Key).Replace('\\', '/')).ToList();
        await Assert.That(changed).IsEquivalentTo([$"Files/Data/{Scene}/content.rtf", "Files/Data/docs.checksum", "Files/search.indexes", "Przykład Testowy.scrivx"]);
        await Assert.That(Reopened().ReadContent(Opened.Find(Scene)).ToMarkdown(Opened.ReadComments(Opened.Find(Scene))))
            .IsEqualTo(markdown.Replace("cicho", "głośno", StringComparison.Ordinal));
    }

    [Test]
    public async Task UpdatesTheSearchIndex()
    {
        Manuscript.Edit(Opened, Scene, "cicho", "głośno");

        await Assert.That(Entry(Scene)!.Element("Text")!.Value).IsEqualTo(TextOf(Scene));
        await Assert.That(TextOf(Scene)).Contains("głośno");
    }

    [Test]
    public async Task IsUndoneToTheSameBytes()
    {
        var before = State();
        Manuscript.Edit(Opened, TestProject.Scene3, "Akapit z wcięciem", "Nowy akapit.\nAkapit z wcięciem");
        await Assert.That(TextOf(TestProject.Scene3)).Contains("\tNowy akapit.\n\tAkapit z wcięciem");

        Allowed.Get<ProjectWriter>().UndoLast(Opened);

        await Assert.That(State()).IsEquivalentTo(before);
    }

    [Test]
    public async Task SameText_WritesNothing()
    {
        var before = State();

        var result = Manuscript.Edit(Opened, Scene, "cicho", "cicho");

        await Assert.That(result.Entry).IsNull();
        await Assert.That(State()).IsEquivalentTo(before);
    }
}