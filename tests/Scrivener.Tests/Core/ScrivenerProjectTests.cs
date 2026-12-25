using System.Xml.Linq;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Text.Models;
using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Core;

/// <summary>Tests on a real project from Scrivener 3.1.6 for Windows.</summary>
public sealed class ScrivenerProjectTests : IDisposable
{
    private readonly TestProject _files = new();

    public void Dispose() => _files.Dispose();

    [Fact]
    public void Binder_HasStructureFromScrivener()
    {
        var project = _files.Open();

        Assert.Equal(["Szkic", "Badania", "Kosz"], project.Roots.Select(r => r.Title));
        Assert.True(project.Find(TestProject.Scene3A).IsInDraft);
        Assert.False(project.Find("Nowy dokument ą").IsInDraft);
        Assert.Equal("Szkic/Rozdział 2 - Środek/Scena 3: Ćma i świeca/Scena 3a: Wspomnienie", project.Find(TestProject.Scene3A).Path);
        Assert.DoesNotContain(project.Items(), i => i.Title == "Do usunięcia");
    }

    [Fact]
    public void Open_OlderFormat_IsRefusedInsteadOfLookingEmpty()
    {
        var data = Path.Combine(_files.DirectoryPath, "Files", "Data");
        Directory.CreateDirectory(Path.Combine(_files.DirectoryPath, "Files", "Docs"));
        _files.Open(); // a leftover Docs folder next to Data does not matter

        Directory.Delete(data, recursive: true);

        Assert.Contains("older than Scrivener 3", Assert.Throws<ScrivenerException>(_files.Open).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Draft_IsRecognizedByTypeNotTitle()
    {
        var xml = XDocument.Load(_files.ScrivxPath);
        xml.Descendants("BinderItem").Single(i => (string?)i.Attribute("Type") == "DraftFolder").Element("Title")!.Value = "Badania";
        xml.Save(_files.ScrivxPath);

        Assert.True(_files.Open().Find(TestProject.Scene1).IsInDraft);
    }

    [Fact]
    public void Content_IsDecodedExactly()
    {
        var project = _files.Open();
        var text = project.ReadContent(project.Find(TestProject.Scene1)).PlainText;

        Assert.StartsWith("Zażółć gęślą jaźń. Ala wypłynęła żółtą łodzią z Przystani Żółw, a Wisłoka szumiała cicho.", text, StringComparison.Ordinal);
        Assert.Contains("„Nie wracaj przed zmierzchem” — powiedział Borys… Cena biletu: 12,50 € albo 3 grosze.", text, StringComparison.Ordinal);
        Assert.Contains("ZAŻÓŁĆ GĘŚLĄ JAŹŃ. Znaki spoza polskiego: Ñandú, Straße, Привет, 日本語, 🙂.", text, StringComparison.Ordinal);
    }

    /// <summary>An independent source: the text that Scrivener itself saved in search.indexes.</summary>
    [Fact]
    public void ContentNotesAndSynopsis_MatchScrivenersOwnIndex()
    {
        var project = _files.Open();
        var index = XDocument.Load(Path.Combine(_files.DirectoryPath, "Files", "search.indexes"));
        var compared = 0;
        foreach (var entry in index.Descendants("Document"))
        {
            var item = project.Find((string)entry.Attribute("ID")!);
            Assert.Equal(Clean(entry, "Text"), project.ReadContent(item).PlainText);
            Assert.Equal(Clean(entry, "Notes"), project.ReadNotes(item).PlainText);
            Assert.Equal(Clean(entry, "Synopsis"), project.ReadSynopsis(item));
            compared++;
        }

        Assert.True(compared >= 10);

        static string Clean(XElement entry, string name) =>
            string.Join('\n', ((string?)entry.Element(name) ?? "").Split('\n').Select(l => l.TrimEnd())).TrimEnd();
    }

    [Fact]
    public void Markdown_HasFormattingLinksAndNotes()
    {
        var project = _files.Open();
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

    [Fact]
    public void Metadata_IsResolvedToNames()
    {
        var project = _files.Open();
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
        var project = _files.Open();

        // 56: the bar under the editor; 119: writing.history of 2026-12-21.
        Assert.Equal(56, project.CountWords(project.Find(TestProject.Scene1)));
        Assert.Equal(119, project.Items().Where(i => i.IsInDraft).Sum(project.CountWords));
    }

    [Fact]
    public void Changes_AreVisibleWithoutReopening()
    {
        var project = _files.Open();
        var scene = project.Find(TestProject.Scene1);
        Assert.StartsWith("Ala", project.ReadSynopsis(scene), StringComparison.Ordinal);

        File.WriteAllText(_files.DataFile(TestProject.Scene1, "synopsis.txt"), "Changed źrenica");
        File.WriteAllText(_files.ScrivxPath, File.ReadAllText(_files.ScrivxPath).Replace("Scena 1: Żółta łódź", "Scena 1: New title ł", StringComparison.Ordinal));

        Assert.Equal("Changed źrenica", project.ReadSynopsis(scene));
        Assert.Equal("Scena 1: New title ł", project.Find(TestProject.Scene1).Title);
    }

    [Fact]
    public void Find_UnknownAndAmbiguous_AreClearErrors()
    {
        File.WriteAllText(_files.ScrivxPath, File.ReadAllText(_files.ScrivxPath).Replace("Scena 4: Pusta", "Scena 3a: Wspomnienie", StringComparison.Ordinal));
        var project = _files.Open();

        Assert.Contains("not found", Assert.Throws<ScrivenerException>(() => project.Find("missing")).Message, StringComparison.Ordinal);
        Assert.Contains(TestProject.Scene3A, Assert.Throws<ScrivenerException>(() => project.Find("scena 3A: wspomnienie")).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ItemIdOutsideGuidFormat_NeverBecomesPath()
    {
        File.WriteAllText(Path.Combine(_files.DirectoryPath, "synopsis.txt"), "outside Data");
        File.WriteAllText(_files.ScrivxPath, File.ReadAllText(_files.ScrivxPath).Replace(TestProject.Scene3A, "../..", StringComparison.Ordinal));
        var project = _files.Open();

        Assert.Equal("", project.ReadSynopsis(project.Find("Scena 3a: Wspomnienie")));
    }

    [Fact]
    public void Reading_DoesNotChangeAnyFile()
    {
        var before = Hashes();
        var project = _files.Open();
        foreach (var item in project.ItemsWithTrash())
        {
            _ = project.ReadContent(item).ToMarkdown(project.ReadComments(item)) + project.ReadNotes(item).PlainText + project.ReadSynopsis(item);
        }

        Assert.Equal(before, Hashes());

        Dictionary<string, string> Hashes() => Directory.EnumerateFiles(_files.DirectoryPath, "*", SearchOption.AllDirectories)
            .ToDictionary(f => f, f => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(f))));
    }

    [Fact]
    public void Mentions_CoverEndingsButNotWordMiddles()
    {
        Assert.Matches(TestParts.Statistics.MentionPattern("borys", MentionOptions.None), "A talk with Borysem.");
        Assert.DoesNotMatch(TestParts.Statistics.MentionPattern("Ala", MentionOptions.None), "A tall scala.");
        Assert.DoesNotMatch(TestParts.Statistics.MentionPattern("Borys", MentionOptions.WholeWord), "Borysem");
        Assert.Equal(["One… Two!", "Three? „Four.”", "Pięć"], TestParts.Statistics.Sentences("One… Two!\nThree? „Four.”\nPięć").Chunk(2)
            .Select(c => string.Join(' ', c)));
    }
}