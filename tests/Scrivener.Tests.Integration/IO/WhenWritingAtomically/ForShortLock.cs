using Scrivener.Core.IO.Services;
using Scrivener.Tests.Common.Composition.Services;

using TUnit.Assertions.Enums;
using TUnit.Core.Enums;

namespace Scrivener.Tests.Integration.IO.WhenWritingAtomically;

public sealed class ForShortLock : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("scrivener mcp łódź ");

    public void Dispose() => _folder.Delete(recursive: true);

    [Test]
    [RunOn(OS.Windows)]
    public async Task WaitsForIt()
    {
        byte[] content = [1, 2, 3];
        var path = Path.Combine(_folder.FullName, "locked.txt");
        await File.WriteAllTextAsync(path, "old", TestContext.Current!.Execution.CancellationToken);
        var blocker = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var write = Task.Run(() => new AtomicFileWriter(TestParts.Retry, TestParts.FileSystem).Write(path, content), TestContext.Current!.Execution.CancellationToken);
        await Task.Delay(300, TestContext.Current!.Execution.CancellationToken);
        await Assert.That(write.IsCompleted).IsFalse();
        await blocker.DisposeAsync();
        await write;

        await Assert.That(await File.ReadAllBytesAsync(path, TestContext.Current!.Execution.CancellationToken)).IsEquivalentTo(content, CollectionOrdering.Matching);
        await Assert.That(Directory.GetFiles(_folder.FullName, "*.tmp")).IsEmpty();
    }
}