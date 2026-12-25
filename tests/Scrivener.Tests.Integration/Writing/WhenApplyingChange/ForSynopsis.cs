using System.Security.Cryptography;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

public sealed class ForSynopsis : ProjectWriterTestBase
{
    [Fact]
    public void ChangesOnlyItsFileChecksumAndIndex_AndUndoRestoresEveryByte()
    {
        var before = State();
        var oldLines = File.ReadAllLines(Path.Combine(Fixture.DirectoryPath, Checksum));
        var writer = Writer();

        var entry = SetSynopsis(writer, "New synopsis: źdźbło")!;

        var after = State();
        Assert.Equal(
            [Data(TestProject.Scene1, "synopsis.txt"), Checksum, "Files/search.indexes"],
            after.Where(f => before[f.Key] != f.Value).Select(f => Path.GetRelativePath(Fixture.DirectoryPath, f.Key).Replace('\\', '/')).Order(StringComparer.Ordinal));
        var newLines = File.ReadAllLines(Path.Combine(Fixture.DirectoryPath, Checksum));
        var synopsis = File.ReadAllBytes(Fixture.DataFile(TestProject.Scene1, "synopsis.txt"));
#pragma warning disable CA5350 // Scrivener's format uses SHA-1.
        Assert.Contains($"{TestProject.Scene1}/synopsis.txt={Convert.ToHexStringLower(SHA1.HashData(synopsis))}", newLines);
#pragma warning restore CA5350
        Assert.Equal(1, oldLines.Zip(newLines).Count(p => p.First != p.Second));
        Assert.Equal(oldLines.Length, newLines.Length);

        var backup = Path.Combine(Assert.Single(Directory.GetDirectories(Backups)), entry.Backup);
        Assert.True(File.Exists(Path.Combine(backup, Scrivx)));
        Assert.True(File.Exists(Path.Combine(backup, "Files", "Data", TestProject.Scene1, "synopsis.txt")));
        Assert.Equal("after ąę", Assert.Single(History()).After);

        Assert.Equal(entry.Id, writer.UndoLast(Fixture.Open()).Undoes);
        Assert.Equal(before, State());
        Assert.Contains("There is no change", Assert.Throws<ScrivenerException>(() => writer.UndoLast(Fixture.Open())).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void WritesNothingWhenUnchanged()
    {
        var current = File.ReadAllText(Fixture.DataFile(TestProject.Scene1, "synopsis.txt"));

        Assert.Null(SetSynopsis(Writer(), current));
        Assert.Empty(History());
    }
}