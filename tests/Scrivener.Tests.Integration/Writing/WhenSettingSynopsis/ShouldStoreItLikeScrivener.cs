using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenSettingSynopsis;

public sealed class ShouldStoreItLikeScrivener : ProjectEditorTestBase
{
    [Fact]
    public void ForTextAndEmptyText()
    {
        Editor.SetSynopsis(Opened, TestProject.Scene2, "First line\r\nsecond line: źdźbło\r\n");

        // LF without a final newline and without a BOM, like tests/fixtures/style/synopsis.txt.
        Assert.Equal("First line\nsecond line: źdźbło"u8, File.ReadAllBytes(Fixture.DataFile(TestProject.Scene2, "synopsis.txt")));
        var scrivener = File.ReadAllBytes(Path.Combine(TestProject.FixturesDirectory, "style", "synopsis.txt"));
        Assert.DoesNotContain((byte)'\r', scrivener);
        Assert.NotEqual((byte)'\n', scrivener[^1]);

        Editor.SetSynopsis(Opened, TestProject.Scene2, " ");
        Assert.False(File.Exists(Fixture.DataFile(TestProject.Scene2, "synopsis.txt")));
        Assert.DoesNotContain($"{TestProject.Scene2}/synopsis.txt", File.ReadAllText(Fixture.DataFile("", "docs.checksum")), StringComparison.Ordinal);
        Assert.Null(Editor.SetSynopsis(Opened, TestProject.Scene2, "").Entry);
        Assert.Throws<ScrivenerException>(() => Editor.SetSynopsis(Opened, TestProject.Scene2, "a\u0001"));
    }
}