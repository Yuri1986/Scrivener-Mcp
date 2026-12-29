using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Wiki.Storage.Services;

namespace Scrivener.Tests.Integration.Storage.WhenSearchingWiki;

public sealed class ForArticlesAndFileNames : WikiReadingTestBase
{
    private readonly WikiCatalog _catalog = new();

    [Test]
    public async Task FindsLinesAndFileNames_AndCountsThem()
    {
        Write("Postacie/Ala.md", "# Ala\n\nPływa żółtą łodzią.\nŻÓŁTĄ też maluje.\n");
        Write("Miejsca/Żółta Przystań.md", "# Przystań\n\nNic tu nie ma.\n");

        var exact = _catalog.Search(TestParts.Wiki(Temporary), "żółtą", null, StringComparison.Ordinal);
        var anyCase = _catalog.Search(TestParts.Wiki(Temporary), " żółt ", null, StringComparison.OrdinalIgnoreCase);

        await Assert.That(exact).IsEqualTo("Matches for “żółtą”: 1\n\n## Postacie/Ala.md\n> Pływa żółtą łodzią.\n");
        await Assert.That(anyCase).IsEqualTo(
            "Matches for “ żółt ”: 3\n\n## Miejsca/Żółta Przystań.md\n\n## Postacie/Ala.md\n> Pływa żółtą łodzią.\n> ŻÓŁTĄ też maluje.\n");
    }

    [Test]
    public async Task Folder_LimitsTheSearch()
    {
        Write("Postacie/Ala.md", "Pływa żółtą łodzią.\n");
        Write("Miejsca/Przystań.md", "Stoi tu żółtą łódź.\n");

        var found = _catalog.Search(TestParts.Wiki(Temporary), "żółtą", "Miejsca", StringComparison.Ordinal);

        await Assert.That(found).IsEqualTo("Matches for “żółtą”: 1\n\n## Miejsca/Przystań.md\n> Stoi tu żółtą łódź.\n");
    }

    [Test]
    public async Task EmptyQuery_IsRefused() =>
        await Assert.That(Assert.Throws<ScrivenerException>(() => _catalog.Search(TestParts.Wiki(Temporary), "  ", null, StringComparison.Ordinal)).Message)
            .IsEqualTo("The parameter query must not be empty.");

    private void Write(string path, string text)
    {
        var file = Path.Combine([Temporary, .. path.Split('/')]);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }
}