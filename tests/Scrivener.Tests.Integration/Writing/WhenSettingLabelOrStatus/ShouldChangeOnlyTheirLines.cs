using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenSettingLabelOrStatus;

public sealed class ShouldChangeOnlyTheirLines : ProjectEditorTestBase
{
    [Fact]
    public void InTheProjectFile()
    {
        var (removed, added) = Diff(() => Editor.SetLabel(Opened, TestProject.Scene1, "pov: borys"));
        Assert.Equal(["                                <LabelID>6</LabelID>"], removed);
        Assert.Equal(["                                <LabelID>7</LabelID>"], added);

        // Scene 3a has an empty <MetaData/>.
        (_, added) = Diff(() => Editor.SetStatus(Opened, TestProject.Scene3A, "Skorygowany szkic"));
        Assert.Contains("<StatusID>3</StatusID>", string.Concat(added), StringComparison.Ordinal);
        Editor.SetLabel(Opened, TestProject.Scene3A, "POV: Ala");
        Assert.Matches(@"<LabelID>6</LabelID>\s*<StatusID>3</StatusID>", string.Join('\n', Scrivx()));

        Editor.SetLabel(Opened, TestProject.Scene3A, "");
        Editor.SetStatus(Opened, TestProject.Scene3A, "");
        Assert.Null(Opened.Definitions.Status(Opened.Find(TestProject.Scene3A)));
        Assert.Contains("<MetaData/>", File.ReadAllText(Fixture.ScrivxPath), StringComparison.Ordinal);

        Assert.Contains("POV: Borys", Assert.Throws<ScrivenerException>(() => Editor.SetLabel(Opened, TestProject.Scene1, "Nobody")).Message, StringComparison.Ordinal);
    }
}