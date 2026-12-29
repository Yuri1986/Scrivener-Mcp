using System.Xml.Linq;

using Scrivener.Core.Project.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Project.WhenLoadingProject;

public sealed class ForProjectFromScrivener : ProjectTestBase
{
    [Test]
    public async Task Binder_HasStructureFromScrivener()
    {
        var project = Fixture.Open();

        await Assert.That(project.Roots.Select(r => r.Title)).IsEquivalentTo(["Szkic", "Badania", "Kosz"], CollectionOrdering.Matching);
        await Assert.That(project.Find(TestProject.Scene3A).IsInDraft).IsTrue();
        await Assert.That(project.Find("Nowy dokument ą").IsInDraft).IsFalse();
        await Assert.That(project.Find(TestProject.Scene3A).Path).IsEqualTo("Szkic/Rozdział 2 - Środek/Scena 3: Ćma i świeca/Scena 3a: Wspomnienie");
        await Assert.That(project.Items()).DoesNotContain(i => i.Title == "Do usunięcia");
    }

    [Test]
    public async Task Draft_IsRecognizedByTypeNotTitle()
    {
        var xml = XDocument.Load(Fixture.ScrivxPath);
        xml.Descendants("BinderItem").Single(i => (string?)i.Attribute("Type") == "DraftFolder").Element("Title")!.Value = "Badania";
        xml.Save(Fixture.ScrivxPath);

        await Assert.That(Fixture.Open().Find(TestProject.Scene1).IsInDraft).IsTrue();
    }

    [Test]
    public async Task Metadata_IsResolvedToNames()
    {
        var project = Fixture.Open();
        var d = project.Definitions;
        var scene1 = project.Find(TestProject.Scene1);

        await Assert.That(d.Label(scene1)).IsEqualTo("POV: Ala");
        await Assert.That(d.Status(scene1)).IsEqualTo("Do zrobienia");
        await Assert.That(d.KeywordsOf(scene1)).IsEquivalentTo(["żeglarstwo", "nowy ślad"], CollectionOrdering.Matching);
        await Assert.That(d.CustomMetadataOf(scene1)["Pora dnia"]).IsEqualTo("świt");
        await Assert.That(d.CustomMetadataOf(scene1)["Miejsce"]).IsEqualTo("Przystań Żółw");
        await Assert.That(d.CustomMetadataOf(scene1)["Data akcji"]).IsEqualTo("2021-12-03");
        await Assert.That(scene1.IncludeInCompile).IsTrue();

        var scene3A = project.Find(TestProject.Scene3A);
        await Assert.That(scene3A.IncludeInCompile).IsFalse();
        await Assert.That(d.Label(scene3A)).IsNull();
    }

    [Test]
    public async Task WordCount_MatchesScrivener()
    {
        var project = Fixture.Open();

        // 56: the bar under the editor; 119: writing.history of 2026-12-21.
        var texts = new DocumentTexts(TestParts.Statistics);
        await Assert.That(texts.CountWords(project, project.Find(TestProject.Scene1))).IsEqualTo(56);
        await Assert.That(project.Items().Where(i => i.IsInDraft).Sum(i => texts.CountWords(project, i))).IsEqualTo(119);
    }
}