using Scrivener.Core.Project.Models;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project.WhenCheckingIntegrity;

public sealed class ForBinderProblems : IntegrityCheckTestBase
{
    [Fact]
    public void DuplicateUuid()
    {
        // Scene 2 and 3a point to the same content; an orphaned directory is left of Scene 3a.
        EditBinder(xml => Element(xml, TestProject.Scene3A).SetAttributeValue("UUID", TestProject.Scene2));

        var problems = Check();

        Assert.Equal(2, problems.Count);
        Assert.Equal(ProblemSeverity.Error, problems[0].Severity);
        Assert.Contains("Scena 3a: Wspomnienie", problems[0].Message, StringComparison.Ordinal);
        Assert.Contains($"Orphaned directory Files/Data/{TestProject.Scene3A}", problems[1].Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null, "has no UUID")]
    [InlineData("../../x", "invalid UUID")]
    public void MissingOrInvalidUuid(string? value, string expected)
    {
        EditBinder(xml => Element(xml, TestProject.Scene3A).SetAttributeValue("UUID", value));

        Assert.Contains(Check(), p => p.Severity == ProblemSeverity.Error && p.Message.Contains(expected, StringComparison.Ordinal));
    }

    [Fact]
    public void MissingDraftFolder()
    {
        EditBinder(xml => xml.Descendants("BinderItem").Single(i => (string?)i.Attribute("Type") == "DraftFolder").SetAttributeValue("Type", "Folder"));

        // An ordinary folder must have a data directory, so there is a second warning too.
        Assert.Contains(Check(), p => p.Severity == ProblemSeverity.Error && p.Message.Contains("DraftFolder", StringComparison.Ordinal));
    }
}