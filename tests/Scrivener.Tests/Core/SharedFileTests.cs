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
        var path = Path.Combine(directory, "Scena ą.rtf");
        File.WriteAllText(path, "{\\rtf1 test}");

        // Symuluje Scrivenera trzymającego plik otwarty do zapisu.
        using var writer = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete);

        var bytes = SharedFile.ReadAllBytes(path);

        Assert.Equal("{\\rtf1 test}"u8.ToArray(), bytes);
    }
}
