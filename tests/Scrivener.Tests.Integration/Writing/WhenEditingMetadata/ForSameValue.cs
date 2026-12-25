using Scrivener.Tests.Common.Project.Services;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Writing.WhenEditingMetadata;

public sealed class ForSameValue : ProjectEditorTestBase
{
    [Test]
    public async Task DoesNotRewriteProject()
    {
        var before = File.ReadAllBytes(Fixture.ScrivxPath);

        await Assert.That(Editor.SetLabel(Opened, TestProject.Scene1, "POV: Ala").Entry).IsNull();
        await Assert.That(Editor.AddKeywords(Opened, TestProject.Scene1, ["Żeglarstwo"]).Entry).IsNull();
        await Assert.That(Editor.SetCustomMetadata(Opened, TestProject.Scene1, "Pora dnia", "Świt").Entry).IsNull();
        await Assert.That(File.ReadAllBytes(Fixture.ScrivxPath)).IsEquivalentTo(before, CollectionOrdering.Matching);
    }
}