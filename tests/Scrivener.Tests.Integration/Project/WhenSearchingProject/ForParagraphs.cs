using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Project.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project.WhenSearchingProject;

public sealed class ForParagraphs : ProjectTestBase
{
    private readonly ProjectSearch _search = new(TestParts.Statistics);

    [Test]
    public async Task CaseSensitiveSearch_FindsOnlyTheSameCase()
    {
        var project = Fixture.Open();

        await Assert.That(_search.Paragraphs(project, "ZAŻÓŁĆ GĘŚLĄ", TestProject.Scene1, StringComparison.Ordinal, 0))
            .StartsWith("Paragraphs with “ZAŻÓŁĆ GĘŚLĄ”: 1\n");
        await Assert.That(_search.Paragraphs(project, "ZAŻÓŁĆ GĘŚLĄ", TestProject.Scene1, StringComparison.OrdinalIgnoreCase, 0))
            .StartsWith("Paragraphs with “ZAŻÓŁĆ GĘŚLĄ”: 2\n");
    }

    [Test]
    public async Task Context_AddsTheParagraphsAroundAHit()
    {
        var project = Fixture.Open();

        var alone = _search.Paragraphs(project, "ZAŻÓŁĆ GĘŚLĄ", TestProject.Scene1, StringComparison.Ordinal, 0);
        var withContext = _search.Paragraphs(project, "ZAŻÓŁĆ GĘŚLĄ", TestProject.Scene1, StringComparison.Ordinal, 1);

        await Assert.That(Quoted(alone)).IsEqualTo(1);
        await Assert.That(Quoted(withContext)).IsGreaterThan(1);
        await Assert.That(withContext).StartsWith("Paragraphs with “ZAŻÓŁĆ GĘŚLĄ”: 1\n");

        static int Quoted(string text) => text.Split('\n').Count(line => line.StartsWith("> ", StringComparison.Ordinal));
    }

    [Test]
    public async Task EmptyQuery_IsRefused() =>
        await Assert.That(Assert.Throws<ScrivenerException>(() => _search.Paragraphs(Fixture.Open(), " ", null, StringComparison.Ordinal, 0)).Message)
            .IsEqualTo("The parameter query must not be empty.");
}