using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Platform.Services;

namespace Scrivener.Tests.Integration.IO.WhenReadingSharedFile;

public sealed class ForLongPath
{
    [WindowsOnlyFact]
    public void WithPolishCharactersAndSpaces_CanBeWrittenAndRead()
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

            Assert.Equal("content ść"u8.ToArray(), TestParts.Files.ReadAllBytes(path));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}