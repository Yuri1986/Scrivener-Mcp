using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Writing.WhenSettingLabelOrStatus;

public sealed class ShouldChangeOnlyTheirLines : ProjectEditorTestBase
{
    [Test]
    public async Task InTheProjectFile()
    {
        var (removed, added) = Diff(() => Editor.SetLabel(Opened, TestProject.Scene1, "pov: borys"));
        await Assert.That(removed).IsEquivalentTo(["                                <LabelID>6</LabelID>"], CollectionOrdering.Matching);
        await Assert.That(added).IsEquivalentTo(["                                <LabelID>7</LabelID>"], CollectionOrdering.Matching);

        // Scene 3a has an empty <MetaData/>.
        (_, added) = Diff(() => Editor.SetStatus(Opened, TestProject.Scene3A, "Skorygowany szkic"));
        await Assert.That(string.Concat(added)).Contains("<StatusID>3</StatusID>");
        Editor.SetLabel(Opened, TestProject.Scene3A, "POV: Ala");
        await Assert.That(string.Join('\n', Scrivx())).Matches(@"<LabelID>6</LabelID>\s*<StatusID>3</StatusID>");

        Editor.SetLabel(Opened, TestProject.Scene3A, "");
        Editor.SetStatus(Opened, TestProject.Scene3A, "");
        await Assert.That(Opened.Definitions.Status(Opened.Find(TestProject.Scene3A))).IsNull();
        await Assert.That(File.ReadAllText(Fixture.ScrivxPath)).Contains("<MetaData/>");

        await Assert.That(Assert.Throws<ScrivenerException>(() => Editor.SetLabel(Opened, TestProject.Scene1, "Nobody")).Message).Contains("POV: Borys");
    }
}