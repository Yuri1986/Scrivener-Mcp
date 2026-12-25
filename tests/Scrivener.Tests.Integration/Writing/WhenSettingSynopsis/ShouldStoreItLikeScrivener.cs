using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Writing.WhenSettingSynopsis;

public sealed class ShouldStoreItLikeScrivener : ProjectEditorTestBase
{
    [Test]
    public async Task ForTextAndEmptyText()
    {
        Editor.SetSynopsis(Opened, TestProject.Scene2, "First line\r\nsecond line: źdźbło\r\n");

        // LF without a final newline and without a BOM, like tests/fixtures/style/synopsis.txt.
        await Assert.That(File.ReadAllBytes(Fixture.DataFile(TestProject.Scene2, "synopsis.txt"))).IsEquivalentTo("First line\nsecond line: źdźbło"u8.ToArray(), CollectionOrdering.Matching);
        var scrivener = File.ReadAllBytes(Path.Combine(TestProject.FixturesDirectory, "style", "synopsis.txt"));
        await Assert.That(scrivener).DoesNotContain((byte)'\r');
        await Assert.That(scrivener[^1]).IsNotEqualTo((byte)'\n');

        Editor.SetSynopsis(Opened, TestProject.Scene2, " ");
        await Assert.That(File.Exists(Fixture.DataFile(TestProject.Scene2, "synopsis.txt"))).IsFalse();
        await Assert.That(File.ReadAllText(Fixture.DataFile("", "docs.checksum"))).DoesNotContain($"{TestProject.Scene2}/synopsis.txt");
        await Assert.That(Editor.SetSynopsis(Opened, TestProject.Scene2, "").Entry).IsNull();
        Assert.Throws<ScrivenerException>(() => Editor.SetSynopsis(Opened, TestProject.Scene2, "a\u0001"));
    }
}