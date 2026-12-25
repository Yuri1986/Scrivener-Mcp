using Scrivener.Core.Rtf.Models;
using Scrivener.Tests.Common.Images.Services;

namespace Scrivener.Tests.Unit.Rtf.WhenSizingImage;

public sealed class ForPageWidth
{
    [Theory]
    [InlineData(1024, 1024, 0, 8640, 8640)]
    [InlineData(100, 50, 0, 1500, 750)]
    [InlineData(100, 50, 200, 3000, 1500)]
    [InlineData(500, 5000, 0, 1200, 12000)]
    public void FitsThePage(int width, int height, int wanted, int expectedWidth, int expectedHeight) =>
        Assert.Equal((expectedWidth, expectedHeight), (RtfImage.Read(TestImages.Png(width, height))! with { DisplayWidth = wanted }).Size);
}