using System.Xml.Linq;

using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project.WhenLoadingProject;

public sealed class ForProjectFromScrivener : ProjectTestBase
{
    [Fact]
    public void Binder_HasStructureFromScrivener()
    {
        var project = Fixture.Open();

        Assert.Equal(["Szkic", "Badania", "Kosz"], project.Roots.Select(r => r.Title));
        Assert.True(project.Find(TestProject.Scene3A).IsInDraft);
        Assert.False(project.Find("Nowy dokument ą").IsInDraft);
        Assert.Equal("Szkic/Rozdział 2 - Środek/Scena 3: Ćma i świeca/Scena 3a: Wspomnienie", project.Find(TestProject.Scene3A).Path);
        Assert.DoesNotContain(project.Items(), i => i.Title == "Do usunięcia");
    }

    [Fact]
    public void Draft_IsRecognizedByTypeNotTitle()
    {
        var xml = XDocument.Load(Fixture.ScrivxPath);
        xml.Descendants("BinderItem").Single(i => (string?)i.Attribute("Type") == "DraftFolder").Element("Title")!.Value = "Badania";
        xml.Save(Fixture.ScrivxPath);

        Assert.True(Fixture.Open().Find(TestProject.Scene1).IsInDraft);
    }

    [Fact]
    public void Metadata_IsResolvedToNames()
    {
        var project = Fixture.Open();
        var d = project.Definitions;
        var scene1 = project.Find(TestProject.Scene1);

        Assert.Equal("POV: Ala", d.Label(scene1));
        Assert.Equal("Do zrobienia", d.Status(scene1));
        Assert.Equal(["żeglarstwo", "nowy ślad"], d.KeywordsOf(scene1));
        Assert.Equal("świt", d.CustomMetadataOf(scene1)["Pora dnia"]);
        Assert.Equal("Przystań Żółw", d.CustomMetadataOf(scene1)["Miejsce"]);
        Assert.Equal("2021-12-03", d.CustomMetadataOf(scene1)["Data akcji"]);
        Assert.True(scene1.IncludeInCompile);

        var scene3A = project.Find(TestProject.Scene3A);
        Assert.False(scene3A.IncludeInCompile);
        Assert.Null(d.Label(scene3A));
    }

    [Fact]
    public void WordCount_MatchesScrivener()
    {
        var project = Fixture.Open();

        // 56: the bar under the editor; 119: writing.history of 2026-12-21.
        Assert.Equal(56, project.CountWords(project.Find(TestProject.Scene1)));
        Assert.Equal(119, project.Items().Where(i => i.IsInDraft).Sum(project.CountWords));
    }
}