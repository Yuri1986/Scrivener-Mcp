using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Images.Services;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Exchange.WhenImportingArticle;

public sealed class ForImages : ArticleViewTestBase
{
    [Test]
    public async Task EmbedsThem()
    {
        var id = ImportWithImages();

        await Assert.That(Rtf(id)).Contains("{\\*\\shppict{\\pict\\picw1200\\pich600\\picwgoal4500\\pichgoal2250\\pngblip 89504e47");
        await Assert.That(Rtf(id)).Contains("{\\*\\shppict{\\pict\\picw100\\pich200\\picwgoal1500\\pichgoal3000\\jpegblip ffd8");
        await Assert.That(Read(id).ImageCount).IsEqualTo(2);
        await Assert.That(Read(id).ToMarkdown()).Contains("\n\n![image]\n\nNext to ![image] he stands.\n\n!");
        await Assert.That(Read(id).PlainText).Contains("![[missing.png]] and ![x](https://example.com/x.png)");
        await Assert.That(Read(id).PlainText).DoesNotContain("image");
        await Assert.That((Status(id).State, Status(id).IsOutdated)).IsEqualTo((LinkState.Synced, false));
        await Assert.That(TestParts.Integrity.Run(Opened)).IsEmpty();
    }

    [Test]
    [Arguments("![[../secret.png]]")]
    [Arguments("![x](../../secret.png)")]
    [Arguments("![[damaged.png]]")]
    [Arguments("![[.hidden/a.png]]")]
    [Arguments("![[drawing.svg]]")]
    [Arguments("`![[good.png]]`")]
    public async Task LeavesUnusableOnesLiteral(string embed)
    {
        File.WriteAllBytes(Path.Combine(Fixture.Root, "secret.png"), TestImages.Png(1, 1));
        WriteImage("damaged.png", [1, 2, 3]);
        WriteImage(".hidden/a.png", TestImages.Png(1, 1));
        WriteImage("drawing.svg", TestImages.Png(1, 1));
        WriteImage("good.png", TestImages.Png(1, 1));
        var id = ImportWithImages($"Text {embed}.\n");

        await Assert.That(Read(id).ImageCount).IsEqualTo(0);
        await Assert.That(Read(id).PlainText).Contains(embed.Trim('`'));
    }
}