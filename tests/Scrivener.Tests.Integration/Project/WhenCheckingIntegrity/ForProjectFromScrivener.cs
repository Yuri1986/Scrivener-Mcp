namespace Scrivener.Tests.Integration.Project.WhenCheckingIntegrity;

public sealed class ForProjectFromScrivener : IntegrityCheckTestBase
{
    [Fact]
    public void HasNoProblems() => Assert.Empty(Check());
}