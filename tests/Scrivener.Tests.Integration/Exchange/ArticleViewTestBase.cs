using System.Text;

using Scrivener.Core.Configuration.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Rtf.Models;
using Scrivener.Core.Writing.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;
using Scrivener.Wiki.Exchange.Services;
using Scrivener.Wiki.Storage.Abstractions;
using Scrivener.Wiki.Synchronization.Models;
using Scrivener.Wiki.Synchronization.Services;

namespace Scrivener.Tests.Integration.Exchange;

/// <summary>Articles in their readable form and their return to wiki syntax.</summary>
public abstract class ArticleViewTestBase : IDisposable
{
    protected const string Ala = "Postacie/Ala.md";
    protected const string Text = """
        ---
        title: Ala
        ---
        Sails with [[Borys]] to [[Gród Żmijowy#Gate|the gród]], see [[Miejsca/Gród Żmijowy]] and [[Nobody]].
        Plain **[Borys](Borys.md#age)** and ![[Borys]].

        #### Matters *to* **the plot ł**

        > [!warning]- Beware of [[Borys|old Borys]]
        > Content ść

        > [!note]
        > No title ł

        - [ ] ask [[Borys]]
        - [x] done

        ```dataview
        LIST FROM [[Borys]]

          WHERE *x*
        ```

        | [[Borys]] | b |

        `[[Borys]]` <!-- [[Borys]] -->
        """;

    protected TestProject Fixture { get; } = new();
    protected string Root { get; }

    protected ScrivenerProject Opened { get; }

    protected IWikiStore Store { get; }

    protected ProjectWriter Writer { get; }

    protected WikiExchange Exchange { get; }

    protected WikiSync Sync { get; }

    protected ArticleViewTestBase()
    {
        Root = Path.Combine(Fixture.Root, "Wiki");
        Write(Ala, Text);
        Write("Postacie/Borys.md", "Knows [[Ala]].\n");
        Write("Miejsca/Gród Żmijowy.md", "A city.\n");
        Opened = Fixture.Open();
        foreach (var item in Opened.ItemsWithTrash().Where(i => i.Parent is not null))
        {
            Directory.CreateDirectory(Fixture.DataFile(item.Id, ""));
        }

        var options = new ServerOptions { ProjectRoots = [Fixture.Root], AllowWrites = true, BackupDirectory = Path.Combine(Fixture.Root, "backups"), WikiRoot = Root };
        var services = new TestServices(options);
        Writer = services.Get<ProjectWriter>();
        Exchange = services.Get<WikiExchange>();
        Sync = services.Get<WikiSync>();
        Store = TestParts.Wiki(Root, "wikilinks");
    }

    public void Dispose()
    {
        Fixture.Dispose();
        GC.SuppressFinalize(this);
    }

    protected void Write(string path, string text)
    {
        var full = Path.Combine([Root, .. path.Split('/')]);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text.ReplaceLineEndings("\n"));
    }

    protected string Import(string path) => Exchange.Import(Opened, Store, path, null).Id;

    protected (string Ala, string Borys, string Place) ImportAll()
    {
        var (borys, place) = (Import("Postacie/Borys.md"), Import("Miejsca/Gród Żmijowy.md"));
        return (Import(Ala), borys, place);
    }

    protected RtfDocument Read(string id) => Opened.ReadContent(Opened.Find(id));

    protected LinkStatus Status(string id) => Assert.Single(Sync.Status(Opened, Store, id, null));

    /// <summary>An edit by the author: the same document with different Markdown.</summary>
    protected void Edit(string id, Func<string, string> change)
    {
        var (rtf, styles) = TestParts.Writer.FromMarkdown(change(Read(id).ToMarkdown()), null, Opened.Styles);
        File.WriteAllBytes(Fixture.DataFile(id, "content.rtf"), rtf);
        File.WriteAllBytes(Fixture.DataFile(id, "content.styles"), styles ?? []);
    }

    protected string Pushed(string id)
    {
        Assert.Equal(LinkState.Push, Status(id).State);
        Sync.Push(Opened, Store, id, PushStep.Write, OtherSideChanges.Protect);
        Assert.Equal((LinkState.Synced, false), (Status(id).State, Status(id).IsOutdated));
        return Store.Read(Ala).Unlinked;
    }

    /// <summary>The file header is enough: the server reads the dimensions and copies the rest without decoding.</summary>
    protected static byte[] Png(int width, int height) =>
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, .. "IHDR"u8, 0, 0, (byte)(width >> 8), (byte)width, 0, 0, (byte)(height >> 8), (byte)height, 8, 2, 0, 0, 0];

    protected static byte[] Jpeg(int width, int height) =>
        [0xFF, 0xD8, 0xFF, 0xE0, 0, 4, 1, 2, 0xFF, 0xC0, 0, 11, 8, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width, 1, 1, 0x11, 0, 0xFF, 0xD9];

    protected void WriteImage(string path, byte[] content)
    {
        Write(path, "");
        File.WriteAllBytes(Path.Combine([Root, .. path.Split('/')]), content);
    }

    protected string Rtf(string id) => File.ReadAllText(Fixture.DataFile(id, "content.rtf"), Encoding.Latin1);

    protected const string WithImages = "Beginning ą.\n\n![[map żmij.png|300]]\n\nNext to ![Ala](../Pictures/ala.jpg \"Portrait\") he stands.\n\n![[missing.png]] and ![x](https://example.com/x.png)\n";

    protected string ImportWithImages(string text = WithImages)
    {
        WriteImage("Pictures/map żmij.png", Png(1200, 600));
        WriteImage("Pictures/ala.jpg", Jpeg(100, 200));
        Write(Ala, text);
        return Import(Ala);
    }

    /// <summary>An edit by the author in a document with images; inserts images in place of ![image].</summary>
    protected void EditWithImages(string id, string shown, string changed)
    {
        var text = Read(id).ToMarkdown();
        Assert.Contains(shown, text, StringComparison.Ordinal);
        text = text.Replace(shown, changed, StringComparison.Ordinal).Replace(RtfDocument.ImageText, "![](scrivimg://x)", StringComparison.Ordinal);
        var (rtf, styles) = TestParts.Writer.FromMarkdown(text, null, Opened.Styles, _ => RtfImage.Read(Png(1, 1)));
        File.WriteAllBytes(Fixture.DataFile(id, "content.rtf"), rtf);
        File.WriteAllBytes(Fixture.DataFile(id, "content.styles"), styles ?? []);
    }
}