using Scrivener.Tests.Common.IO.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenEditingMetadata;

public sealed class ShouldUndoToOriginalBytes : ProjectEditorTestBase
{
    [Test]
    public async Task AndLeaveDraftContentAlone()
    {
        var before = FolderState.OfFiles(Fixture.DirectoryPath);
        Editor.SetSynopsis(Opened, TestProject.Scene1, "a");
        Editor.AppendNote(Opened, TestProject.Scene1, "b", "c");
        Editor.SetLabel(Opened, TestProject.Scene1, "POV: Borys");
        Editor.SetStatus(Opened, TestProject.Scene1, "Gotowe");
        Editor.AddKeywords(Opened, TestProject.Scene1, ["d"]);
        Editor.SetCustomMetadata(Opened, TestProject.Scene1, "Miejsce", "e");

        foreach (var f in FolderState.OfFiles(Fixture.DirectoryPath).Where(f => f.Key.EndsWith("content.rtf", StringComparison.Ordinal)))
        {
            await Assert.That(f.Value).IsEqualTo(before[f.Key]);
        }
        for (var i = 0; i < 6; i++)
        {
            Writer.UndoLast(Opened);
        }

        await Assert.That(FolderState.OfFiles(Fixture.DirectoryPath)).IsEquivalentTo(before);
    }
}