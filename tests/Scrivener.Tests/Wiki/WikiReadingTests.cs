using System.Diagnostics;
using System.Text;
using Scrivener.Core;
using Scrivener.Tests.Infrastructure;
using Scrivener.Wiki;

namespace Scrivener.Tests.Wiki;

public sealed class WikiReadingTests : IDisposable
{
    private readonly string temporary = Path.Combine(Path.GetTempPath(), "ScrivenerMcpTests", "Wiki żółta " + Guid.NewGuid().ToString("N"));

    public WikiReadingTests() => Directory.CreateDirectory(temporary);

    public void Dispose() => Directory.Delete(temporary, recursive: true);

    private static string Folder(string dialect) => Path.Combine(TestProject.FixturesDirectory, "wiki", dialect);

    private static FileWikiStore Store(string dialect) => new(Folder(dialect));

    [Theory]
    [InlineData("markdown", 6)]
    [InlineData("wikilinks", 4)]
    public void Articles_RoundTripByteForByte(string dialect, int count)
    {
        var store = Store(dialect);
        var paths = store.List();

        Assert.Equal(count, paths.Count);
        Assert.All(paths, p => Assert.Equal(File.ReadAllBytes(Path.Combine(Folder(dialect), p)), store.Read(p).ToBytes()));
    }

    [Fact]
    public void List_SkipsToolFoldersAndOtherFiles() => Assert.Equal(
        ["Linie poziome.md", "Miejsca/Gród Żmijowy.md", "Postacie/Ala.md", "Postacie/Borys.md", "Pusty.md", "Zepsuty.md"],
        Store("markdown").List());

    [Fact]
    public void FrontMatter_IsRead()
    {
        var ala = Store("markdown").Read("Postacie/Ala");
        Assert.Equal("Postacie/Ala.md", ala.Path);
        Assert.Equal("Ala z Przystani", ala.Title);
        Assert.Equal("Przewoźniczka: zna *każdy* nurt.", ala.Summary);
        Assert.Equal(["postać", "rzeka/przewoźnicy"], ala.Tags);
        Assert.Null(ala.Link);
        Assert.StartsWith("# Ala", ala.Body, StringComparison.Ordinal);

        var borys = Store("markdown").Read("Postacie\\Borys.md");
        Assert.Equal("Borys", borys.Title);
        Assert.Equal(["postać", "borys"], borys.Tags);
        Assert.Equal(new ScrivenerLink("11111111-2222-3333-4444-555555555555", TestProject.Scene1, "2026-12-23T10:00:00Z", "abc"), borys.Link);
    }

    [Theory]
    [InlineData("Linie poziome", false)]
    [InlineData("Miejsca/Gród Żmijowy", false)]
    [InlineData("Pusty", false)]
    [InlineData("Zepsuty", true)]
    public void MissingOrBrokenFrontMatter_LeavesArticleReadable(string path, bool isBroken)
    {
        var article = Store("markdown").Read(path);

        Assert.Equal(isBroken, article.FrontMatterError is not null);
        Assert.Equal(path.Split('/')[^1], article.Title);
        Assert.Equal(isBroken, article.FrontMatter.Length > 0);
    }

    [Fact]
    public void MarkdownDialect_FindsAndResolvesLinks()
    {
        var store = Store("markdown");
        var dialect = WikiDialects.Get("markdown");
        var article = store.Read("Postacie/Ala.md");
        var links = dialect.FindLinks(article.Body);

        Assert.Equal([new("Borys.md", "Borysem"), new("../Miejsca/Gród Żmijowy.md", "Grodu Żmijowego"), new("Nikt.md", "brakujący")], links);
        Assert.Equal(["Postacie/Borys.md", "Miejsca/Gród Żmijowy.md", null], links.Select(l => dialect.Resolve(l, article.Path, store.List())));
        Assert.Null(dialect.Resolve(new WikiLink("../../Postacie/Ala.md", ""), article.Path, store.List()));
        Assert.Empty(dialect.FindTags("#tag"));
    }

    [Fact]
    public void WikilinksDialect_FindsLinksAndTags()
    {
        var store = Store("wikilinks");
        var dialect = WikiDialects.Get("WikiLinks");
        var article = store.Read("Postacie/Ala.md");
        var links = dialect.FindLinks(article.Body);

        Assert.Equal(
            [
                new("Borys", "Borys"), new("Gród Żmijowy", "grodu"), new("Miejsca/Gród Żmijowy", "Miejsca/Gród Żmijowy"),
                new("Nieistniejący", "Nieistniejący"), new("Borys.md", "Borys"),
            ],
            links);
        Assert.Equal(
            ["Postacie/Borys.md", "Miejsca/Gród Żmijowy.md", "Miejsca/Gród Żmijowy.md", null, "Postacie/Borys.md"],
            links.Select(l => dialect.Resolve(l, article.Path, store.List())));
        Assert.Equal(["rzeka/przewoźnicy", "żółty"], dialect.FindTags(article.Body));
    }

    [Fact]
    public void UnknownDialect_IsRefusedWithList() =>
        Assert.Contains("markdown, wikilinks", Assert.Throws<ScrivenerException>(() => WikiDialects.Get("org")).Message, StringComparison.Ordinal);

    [Theory]
    [InlineData("../poza.md")]
    [InlineData("Postacie/../../poza.md")]
    [InlineData("Postacie/..\\..\\poza")]
    [InlineData("/etc/poza.md")]
    [InlineData("C:\\Pisanie\\poza.md")]
    [InlineData("Postacie/Ala.md:strumień.md")]
    [InlineData(".narzedzie/ustawienia.md")]
    [InlineData("")]
    public void Read_RefusesPathsOutsideWiki(string path) =>
        Assert.Contains("ścieżka", Assert.Throws<ScrivenerException>(() => Store("markdown").Read(path)).Message, StringComparison.Ordinal);

    [Fact]
    public void Read_RefusesOtherEncodings()
    {
        File.WriteAllBytes(Path.Combine(temporary, "stary.md"), [0xB9, 0xEA]);

        Assert.Contains("UTF-8", Assert.Throws<ScrivenerException>(() => new FileWikiStore(temporary).Read("stary")).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MissingRoot_IsRefused() =>
        Assert.Contains("nie istnieje", Assert.Throws<ScrivenerException>(() => new FileWikiStore(Path.Combine(temporary, "brak"))).Message, StringComparison.Ordinal);

    [Fact]
    public void Links_LeadingOutside_AreIgnoredAndRefused()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Tworzenie dowiązań na Windows wymaga uprawnień; katalogi sprawdza test złączenia.");
        var (root, outside) = PrepareOutside();
        File.CreateSymbolicLink(Path.Combine(root, "plik.md"), Path.Combine(outside, "tajne.md"));
        Directory.CreateSymbolicLink(Path.Combine(root, "katalog"), outside);

        AssertOutsideIsRefused(root, "plik.md", "katalog/tajne.md");
    }

    [WindowsOnlyFact]
    public void Junction_LeadingOutside_IsIgnoredAndRefused()
    {
        var (root, outside) = PrepareOutside();
        var start = new ProcessStartInfo("cmd.exe") { CreateNoWindow = true };
        foreach (var argument in new[] { "/c", "mklink", "/J", Path.Combine(root, "katalog"), outside })
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)!;
        process.WaitForExit();
        Assert.Equal(0, process.ExitCode);

        AssertOutsideIsRefused(root, "katalog/tajne.md");
        Directory.Delete(Path.Combine(root, "katalog"));
    }

    private (string Root, string Outside) PrepareOutside()
    {
        var root = Directory.CreateDirectory(Path.Combine(temporary, "wiki")).FullName;
        var outside = Directory.CreateDirectory(Path.Combine(temporary, "poza")).FullName;
        File.WriteAllText(Path.Combine(outside, "tajne.md"), "tajne", Encoding.UTF8);
        return (root, outside);
    }

    private static void AssertOutsideIsRefused(string root, params string[] paths)
    {
        var store = new FileWikiStore(root);
        Assert.Empty(store.List());
        Assert.All(paths, p => Assert.Contains(
            "poza katalogiem wiki", Assert.Throws<ScrivenerException>(() => store.Read(p)).Message, StringComparison.Ordinal));
    }
}
