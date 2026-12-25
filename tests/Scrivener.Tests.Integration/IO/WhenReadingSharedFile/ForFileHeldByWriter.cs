using Scrivener.Tests.Common.Composition.Services;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.IO.WhenReadingSharedFile;

public sealed class ForFileHeldByWriter : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "ScrivenerMcpTests", "Zażółć gęślą " + Guid.NewGuid().ToString("N"));

    public ForFileHeldByWriter() => Directory.CreateDirectory(_directory);

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Test]
    public async Task CanStillBeRead()
    {
        var path = Path.Combine(_directory, "Scene ą.rtf");
        File.WriteAllText(path, "{\\rtf1 test}");

        // Simulates Scrivener holding the file open for writing.
        using var writer = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete);

        var bytes = TestParts.Files.ReadAllBytes(path);

        await Assert.That(bytes).IsEquivalentTo("{\\rtf1 test}"u8.ToArray(), CollectionOrdering.Matching);
    }
}