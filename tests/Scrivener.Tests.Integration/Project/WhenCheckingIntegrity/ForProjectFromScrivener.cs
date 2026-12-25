namespace Scrivener.Tests.Integration.Project.WhenCheckingIntegrity;

public sealed class ForProjectFromScrivener : IntegrityCheckTestBase
{
    [Test]
    public async Task HasNoProblems() => await Assert.That(Check()).IsEmpty();
}