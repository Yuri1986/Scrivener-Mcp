using Scrivener.Core.IO.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Platform.Services;
using Scrivener.Tests.Integration.Writing;

namespace Scrivener.Tests.Integration.IO.WhenWritingAtomically;

public sealed class ForShortLock : ProjectWriterTestBase
{
    [WindowsOnlyFact]
    public async Task WaitsForIt()
    {
        var path = Path.Combine(Fixture.Root, "locked.txt");
        await File.WriteAllTextAsync(path, "old", TestContext.Current.CancellationToken);
        var blocker = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var write = Task.Run(() => new AtomicFileWriter(TestParts.Retry).Write(path, Rtf), TestContext.Current.CancellationToken);
        await Task.Delay(300, TestContext.Current.CancellationToken);
        Assert.False(write.IsCompleted);
        await blocker.DisposeAsync();
        await write;

        Assert.Equal(Rtf, await File.ReadAllBytesAsync(path, TestContext.Current.CancellationToken));
        Assert.Empty(Directory.GetFiles(Fixture.Root, "*.tmp"));
    }
}