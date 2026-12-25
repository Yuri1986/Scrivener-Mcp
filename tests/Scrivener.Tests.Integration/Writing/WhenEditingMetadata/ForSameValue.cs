using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenEditingMetadata;

public sealed class ForSameValue : ProjectEditorTestBase
{
    [Fact]
    public void DoesNotRewriteProject()
    {
        var before = File.ReadAllBytes(Fixture.ScrivxPath);

        Assert.Null(Editor.SetLabel(Opened, TestProject.Scene1, "POV: Ala").Entry);
        Assert.Null(Editor.AddKeywords(Opened, TestProject.Scene1, ["Żeglarstwo"]).Entry);
        Assert.Null(Editor.SetCustomMetadata(Opened, TestProject.Scene1, "Pora dnia", "Świt").Entry);
        Assert.Equal(before, File.ReadAllBytes(Fixture.ScrivxPath));
    }
}