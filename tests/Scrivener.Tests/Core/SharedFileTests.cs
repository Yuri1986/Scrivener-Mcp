using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Core;

public sealed class SharedFileTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "ScrivenerMcpTests", "Zażółć gęślą " + Guid.NewGuid().ToString("N"));

    public SharedFileTests() => Directory.CreateDirectory(_directory);

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public void ReadAllBytes_WhileAnotherWriterHoldsTheFile_Succeeds()
    {
        var path = Path.Combine(_directory, "Scene ą.rtf");
        File.WriteAllText(path, "{\\rtf1 test}");

        // Simulates Scrivener holding the file open for writing.
        using var writer = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete);

        var bytes = TestParts.Files.ReadAllBytes(path);

        Assert.Equal("{\\rtf1 test}"u8.ToArray(), bytes);
    }
}