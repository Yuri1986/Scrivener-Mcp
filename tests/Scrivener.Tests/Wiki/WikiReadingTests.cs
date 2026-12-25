using System.Diagnostics;
using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Infrastructure;
using Scrivener.Wiki.Dialects.Models;
using Scrivener.Wiki.Dialects.Services;
using Scrivener.Wiki.Storage.Models;
using Scrivener.Wiki.Storage.Services;

namespace Scrivener.Tests.Wiki;

public sealed class WikiReadingTests : IDisposable
{
    private readonly string _temporary = Path.Combine(Path.GetTempPath(), "ScrivenerMcpTests", "Wiki ż " + Guid.NewGuid().ToString("N"));

    public WikiReadingTests() => Directory.CreateDirectory(_temporary);

    public void Dispose() => Directory.Delete(_temporary, recursive: true);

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
        ["Broken.md", "Empty.md", "Horizontal rules.md", "Miejsca/Gród Żmijowy.md", "Postacie/Ala.md", "Postacie/Borys.md"],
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
    [InlineData("Horizontal rules", false)]
    [InlineData("Miejsca/Gród Żmijowy", false)]
    [InlineData("Empty", false)]
    [InlineData("Broken", true)]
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
    [InlineData("../outside.md")]
    [InlineData("Postacie/../../outside.md")]
    [InlineData("Postacie/..\\..\\outside")]
    [InlineData("/etc/outside.md")]
    [InlineData("C:\\Writing\\outside.md")]
    [InlineData("Postacie/Ala.md:stream ń.md")]
    [InlineData(".tool/settings.md")]
    [InlineData("")]
    public void Read_RefusesPathsOutsideWiki(string path) =>
        Assert.Contains("path", Assert.Throws<ScrivenerException>(() => Store("markdown").Read(path)).Message, StringComparison.Ordinal);

    [Fact]
    public void Read_RefusesOtherEncodings()
    {
        File.WriteAllBytes(Path.Combine(_temporary, "old.md"), [0xB9, 0xEA]);

        Assert.Contains("UTF-8", Assert.Throws<ScrivenerException>(() => new FileWikiStore(_temporary).Read("old")).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MissingRoot_IsRefused() =>
        Assert.Contains("does not exist", Assert.Throws<ScrivenerException>(() => new FileWikiStore(Path.Combine(_temporary, "missing"))).Message, StringComparison.Ordinal);

    [Fact]
    public void Links_LeadingOutside_AreIgnoredAndRefused()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Creating links on Windows requires privileges; the junction test covers directories.");
        var (root, outside) = PrepareOutside();
        File.CreateSymbolicLink(Path.Combine(root, "file.md"), Path.Combine(outside, "secret.md"));
        Directory.CreateSymbolicLink(Path.Combine(root, "directory"), outside);

        AssertOutsideIsRefused(root, "file.md", "directory/secret.md");
    }

    [WindowsOnlyFact]
    public void Junction_LeadingOutside_IsIgnoredAndRefused()
    {
        var (root, outside) = PrepareOutside();
        var start = new ProcessStartInfo("cmd.exe") { CreateNoWindow = true };
        foreach (var argument in new[] { "/c", "mklink", "/J", Path.Combine(root, "directory"), outside })
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)!;
        process.WaitForExit();
        Assert.Equal(0, process.ExitCode);

        AssertOutsideIsRefused(root, "directory/secret.md");
        Directory.Delete(Path.Combine(root, "directory"));
    }

    private (string Root, string Outside) PrepareOutside()
    {
        var root = Directory.CreateDirectory(Path.Combine(_temporary, "wiki")).FullName;
        var outside = Directory.CreateDirectory(Path.Combine(_temporary, "outside")).FullName;
        File.WriteAllText(Path.Combine(outside, "secret.md"), "secret", Encoding.UTF8);
        return (root, outside);
    }

    private static void AssertOutsideIsRefused(string root, params string[] paths)
    {
        var store = new FileWikiStore(root);
        Assert.Empty(store.List());
        Assert.All(paths, p => Assert.Contains(
            "outside the wiki directory", Assert.Throws<ScrivenerException>(() => store.Read(p)).Message, StringComparison.Ordinal));
    }
}