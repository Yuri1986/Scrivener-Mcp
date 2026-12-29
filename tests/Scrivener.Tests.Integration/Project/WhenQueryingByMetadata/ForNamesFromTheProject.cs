using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Integration.Project.WhenQueryingByMetadata;

public sealed class ForNamesFromTheProject : ProjectTestBase
{
    private readonly MetadataQuery _query = new(TestParts.Names);

    [Test]
    [Arguments("łódź ćma")]
    [Arguments("  ŁÓDŹ ĆMA ")]
    public async Task FindsDocumentsByKeyword_RegardlessOfCaseAndSpaces(string keyword)
    {
        var found = _query.Find(Fixture.Open(), new MetadataConditions(null, null, keyword, null, null));

        await Assert.That(found.Select(i => i.Title)).IsEquivalentTo(["Scena 3a: Wspomnienie"]);
    }

    [Test]
    public async Task UnknownName_IsRefusedWithTheNamesThatExist()
    {
        var project = Fixture.Open();

        var refusal = Assert.Throws<ScrivenerException>(() => _query.Find(project, new MetadataConditions("POV: Nobody", null, null, null, null)));

        await Assert.That(refusal.Message)
            .IsEqualTo($"There is no label “POV: Nobody”. Available: {string.Join(", ", project.Definitions.Labels.Select(l => l.Title))}.");
    }

    [Test]
    public async Task NoCondition_IsRefused() =>
        await Assert.That(Assert.Throws<ScrivenerException>(() => _query.Find(Fixture.Open(), new MetadataConditions(null, null, null, null, null))).Message)
            .IsEqualTo("Provide at least one condition: label, status, keyword or customField.");
}