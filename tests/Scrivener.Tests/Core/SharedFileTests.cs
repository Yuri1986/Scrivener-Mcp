using Scrivener.Core.IO;

namespace Scrivener.Tests.Core;

public sealed class SharedFileTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "ScrivenerMcpTests", "Zażółć gęślą " + Guid.NewGuid().ToString("N"));

    public SharedFileTests() => Directory.CreateDirectory(directory);

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public void ReadAllBytes_WhileAnotherWriterHoldsTheFile_Succeeds()
    {
        var path = Path.Combine(directory, "Scene ą.rtf");
        File.WriteAllText(path, "{\\rtf1 test}");

        // Simulates Scrivener holding the file open for writing.
        using var writer = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete);

        var bytes = SharedFile.ReadAllBytes(path);

        Assert.Equal("{\\rtf1 test}"u8.ToArray(), bytes);
    }
}
