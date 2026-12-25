using Scrivener.Core.Text.Services;

namespace Scrivener.Tests.Unit.Text.WhenComparingPolishMarkers;

public sealed class ShouldReadThemAsEnglish
{
    [Fact]
    public void OnlyWhereTheServerWroteThem() => Assert.Equal(
        "a ![image] [Annotation: x]\n[^1]: Footnote: y\n[^2]: Comment: z\n![obraz](a.png) Przypis: stays",
        new PolishMarkers().ToEnglish("a ![obraz] [Adnotacja: x]\n[^1]: Przypis: y\n[^2]: Komentarz: z\n![obraz](a.png) Przypis: stays"));
}