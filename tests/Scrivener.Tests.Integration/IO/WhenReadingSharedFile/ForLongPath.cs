using Scrivener.Tests.Common.Composition.Services;

using TUnit.Assertions.Enums;
using TUnit.Core.Enums;

namespace Scrivener.Tests.Integration.IO.WhenReadingSharedFile;

public sealed class ForLongPath
{
    [Test]
    [RunOn(OS.Windows)]
    public async Task WithPolishCharactersAndSpaces_CanBeWrittenAndRead()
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
            await Assert.That(path.Length > 260).IsTrue().Because($"The path has only {path.Length} characters.");

            File.WriteAllText(path, "content ść");

            await Assert.That(TestParts.Files.ReadAllBytes(path)).IsEquivalentTo("content ść"u8.ToArray(), CollectionOrdering.Matching);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}