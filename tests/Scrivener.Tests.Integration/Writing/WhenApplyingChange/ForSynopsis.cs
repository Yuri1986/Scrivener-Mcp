using System.Security.Cryptography;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

public sealed class ForSynopsis : ProjectWriterTestBase
{
    [Test]
    public async Task ChangesOnlyItsFileChecksumAndIndex_AndUndoRestoresEveryByte()
    {
        var before = State();
        var oldLines = File.ReadAllLines(Path.Combine(Fixture.DirectoryPath, Checksum));
        var writer = Writer();

        var entry = SetSynopsis(writer, "New synopsis: źdźbło")!;

        var after = State();
        await Assert.That(after.Where(f => before[f.Key] != f.Value).Select(f => Path.GetRelativePath(Fixture.DirectoryPath, f.Key).Replace('\\', '/')).Order(StringComparer.Ordinal)).IsEquivalentTo([Data(TestProject.Scene1, "synopsis.txt"), Checksum, "Files/search.indexes"], CollectionOrdering.Matching);
        var newLines = File.ReadAllLines(Path.Combine(Fixture.DirectoryPath, Checksum));
        var synopsis = File.ReadAllBytes(Fixture.DataFile(TestProject.Scene1, "synopsis.txt"));
#pragma warning disable CA5350 // Scrivener's format uses SHA-1.
        await Assert.That(newLines).Contains($"{TestProject.Scene1}/synopsis.txt={Convert.ToHexStringLower(SHA1.HashData(synopsis))}");
#pragma warning restore CA5350
        await Assert.That(oldLines.Zip(newLines).Count(p => p.First != p.Second)).IsEqualTo(1);
        await Assert.That(newLines.Length).IsEqualTo(oldLines.Length);

        var backup = Path.Combine(Directory.GetDirectories(Backups).Single(), entry.Backup);
        await Assert.That(File.Exists(Path.Combine(backup, Scrivx))).IsTrue();
        await Assert.That(File.Exists(Path.Combine(backup, "Files", "Data", TestProject.Scene1, "synopsis.txt"))).IsTrue();
        await Assert.That(History().Single().After).IsEqualTo("after ąę");

        await Assert.That(writer.UndoLast(Fixture.Open()).Undoes).IsEqualTo(entry.Id);
        await Assert.That(State()).IsEquivalentTo(before);
        await Assert.That(Assert.Throws<ScrivenerException>(() => writer.UndoLast(Fixture.Open())).Message).Contains("There is no change");
    }

    [Test]
    public async Task WritesNothingWhenUnchanged()
    {
        var current = File.ReadAllText(Fixture.DataFile(TestProject.Scene1, "synopsis.txt"));

        await Assert.That(SetSynopsis(Writer(), current)).IsNull();
        await Assert.That(History()).IsEmpty();
    }
}