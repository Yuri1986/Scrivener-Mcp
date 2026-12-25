using Scrivener.Core.IO.Services;
using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Core;

public sealed class WindowsPathTests
{
    [WindowsOnlyFact]
    public void LongPathWithPolishCharactersAndSpaces_CanBeWrittenAndReadWithSharedRead()
    {
        var root = Path.Combine(Path.GetTempPath(), "ScrivenerMcpTests", Guid.NewGuid().ToString("N"));
        var directory = root;
        while (directory.Length < 300)
        {
            directory = Path.Combine(directory, "Zażółć gęślą jaźń — rozdział");
        }

        try
        {
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, "Sample scene ż.rtf");
            Assert.True(path.Length > 260, $"The path has only {path.Length} characters.");

            File.WriteAllText(path, "content ść");

            Assert.Equal("content ść"u8.ToArray(), SharedFile.ReadAllBytes(path));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}