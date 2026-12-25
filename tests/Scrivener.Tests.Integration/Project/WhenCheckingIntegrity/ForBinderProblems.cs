using Scrivener.Core.Project.Models;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project.WhenCheckingIntegrity;

public sealed class ForBinderProblems : IntegrityCheckTestBase
{
    [Test]
    public async Task DuplicateUuid()
    {
        // Scene 2 and 3a point to the same content; an orphaned directory is left of Scene 3a.
        EditBinder(xml => Element(xml, TestProject.Scene3A).SetAttributeValue("UUID", TestProject.Scene2));

        var problems = Check();

        await Assert.That(problems.Count).IsEqualTo(2);
        await Assert.That(problems[0].Severity).IsEqualTo(ProblemSeverity.Error);
        await Assert.That(problems[0].Message).Contains("Scena 3a: Wspomnienie");
        await Assert.That(problems[1].Message).Contains($"Orphaned directory Files/Data/{TestProject.Scene3A}");
    }

    [Test]
    [Arguments(null, "has no UUID")]
    [Arguments("../../x", "invalid UUID")]
    public async Task MissingOrInvalidUuid(string? value, string expected)
    {
        EditBinder(xml => Element(xml, TestProject.Scene3A).SetAttributeValue("UUID", value));

        await Assert.That(Check()).Contains(p => p.Severity == ProblemSeverity.Error && p.Message.Contains(expected, StringComparison.Ordinal));
    }

    [Test]
    public async Task MissingDraftFolder()
    {
        EditBinder(xml => xml.Descendants("BinderItem").Single(i => (string?)i.Attribute("Type") == "DraftFolder").SetAttributeValue("Type", "Folder"));

        // An ordinary folder must have a data directory, so there is a second warning too.
        await Assert.That(Check()).Contains(p => p.Severity == ProblemSeverity.Error && p.Message.Contains("DraftFolder", StringComparison.Ordinal));
    }
}