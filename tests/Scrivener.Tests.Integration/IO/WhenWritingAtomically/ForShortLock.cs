using Scrivener.Core.IO.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Platform.Services;

namespace Scrivener.Tests.Integration.IO.WhenWritingAtomically;

public sealed class ForShortLock : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("scrivener mcp łódź ");

    public void Dispose() => _folder.Delete(recursive: true);

    [WindowsOnlyFact]
    public async Task WaitsForIt()
    {
        byte[] content = [1, 2, 3];
        var path = Path.Combine(_folder.FullName, "locked.txt");
        await File.WriteAllTextAsync(path, "old", TestContext.Current.CancellationToken);
        var blocker = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var write = Task.Run(() => new AtomicFileWriter(TestParts.Retry).Write(path, content), TestContext.Current.CancellationToken);
        await Task.Delay(300, TestContext.Current.CancellationToken);
        Assert.False(write.IsCompleted);
        await blocker.DisposeAsync();
        await write;

        Assert.Equal(content, await File.ReadAllBytesAsync(path, TestContext.Current.CancellationToken));
        Assert.Empty(Directory.GetFiles(_folder.FullName, "*.tmp"));
    }
}