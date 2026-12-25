using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenEditingMetadata;

public sealed class ShouldUndoToOriginalBytes : ProjectEditorTestBase
{
    [Fact]
    public void AndLeaveDraftContentAlone()
    {
        var before = Files();
        Editor.SetSynopsis(Opened, TestProject.Scene1, "a");
        Editor.AppendNote(Opened, TestProject.Scene1, "b", "c");
        Editor.SetLabel(Opened, TestProject.Scene1, "POV: Borys");
        Editor.SetStatus(Opened, TestProject.Scene1, "Gotowe");
        Editor.AddKeywords(Opened, TestProject.Scene1, ["d"]);
        Editor.SetCustomMetadata(Opened, TestProject.Scene1, "Miejsce", "e");

        Assert.All(Files().Where(f => f.Key.EndsWith("content.rtf", StringComparison.Ordinal)), f => Assert.Equal(before[f.Key], f.Value));
        for (var i = 0; i < 6; i++)
        {
            Writer.UndoLast(Opened);
        }

        Assert.Equal(before, Files());

        Dictionary<string, string> Files() => Directory.EnumerateFiles(Fixture.DirectoryPath, "*", SearchOption.AllDirectories)
            .ToDictionary(f => f, f => Convert.ToBase64String(File.ReadAllBytes(f)));
    }
}