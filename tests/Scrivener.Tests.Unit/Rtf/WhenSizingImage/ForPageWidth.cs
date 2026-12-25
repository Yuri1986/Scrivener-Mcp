using Scrivener.Core.Rtf.Models;
using Scrivener.Tests.Common.Images.Services;

namespace Scrivener.Tests.Unit.Rtf.WhenSizingImage;

public sealed class ForPageWidth
{
    [Test]
    [Arguments(1024, 1024, 0, 8640, 8640)]
    [Arguments(100, 50, 0, 1500, 750)]
    [Arguments(100, 50, 200, 3000, 1500)]
    [Arguments(500, 5000, 0, 1200, 12000)]
    public async Task FitsThePage(int width, int height, int wanted, int expectedWidth, int expectedHeight) =>
        await Assert.That((RtfImage.Read(TestImages.Png(width, height))! with { DisplayWidth = wanted }).Size).IsEqualTo((expectedWidth, expectedHeight));
}