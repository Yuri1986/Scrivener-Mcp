using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Images.Services;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Exchange.WhenImportingArticle;

public sealed class ForImages : ArticleViewTestBase
{
    [Fact]
    public void EmbedsThem()
    {
        var id = ImportWithImages();

        Assert.Contains("{\\*\\shppict{\\pict\\picw1200\\pich600\\picwgoal4500\\pichgoal2250\\pngblip 89504e47", Rtf(id), StringComparison.Ordinal);
        Assert.Contains("{\\*\\shppict{\\pict\\picw100\\pich200\\picwgoal1500\\pichgoal3000\\jpegblip ffd8", Rtf(id), StringComparison.Ordinal);
        Assert.Equal(2, Read(id).ImageCount);
        Assert.Contains("\n\n![image]\n\nNext to ![image] he stands.\n\n!", Read(id).ToMarkdown(), StringComparison.Ordinal);
        Assert.Contains("![[missing.png]] and ![x](https://example.com/x.png)", Read(id).PlainText, StringComparison.Ordinal);
        Assert.DoesNotContain("image", Read(id).PlainText, StringComparison.Ordinal);
        Assert.Equal((LinkState.Synced, false), (Status(id).State, Status(id).IsOutdated));
        Assert.Empty(TestParts.Integrity.Run(Opened));
    }

    [Theory]
    [InlineData("![[../secret.png]]")]
    [InlineData("![x](../../secret.png)")]
    [InlineData("![[damaged.png]]")]
    [InlineData("![[.hidden/a.png]]")]
    [InlineData("![[drawing.svg]]")]
    [InlineData("`![[good.png]]`")]
    public void LeavesUnusableOnesLiteral(string embed)
    {
        File.WriteAllBytes(Path.Combine(Fixture.Root, "secret.png"), TestImages.Png(1, 1));
        WriteImage("damaged.png", [1, 2, 3]);
        WriteImage(".hidden/a.png", TestImages.Png(1, 1));
        WriteImage("drawing.svg", TestImages.Png(1, 1));
        WriteImage("good.png", TestImages.Png(1, 1));
        var id = ImportWithImages($"Text {embed}.\n");

        Assert.Equal(0, Read(id).ImageCount);
        Assert.Contains(embed.Trim('`'), Read(id).PlainText, StringComparison.Ordinal);
    }
}