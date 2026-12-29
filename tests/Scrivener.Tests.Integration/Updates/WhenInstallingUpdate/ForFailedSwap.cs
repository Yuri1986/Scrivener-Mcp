using Scrivener.Core.Common.Exceptions;
using Scrivener.Mcp.Updates.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.IO.Services;
using Scrivener.Tests.Common.Updates.Services;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Updates.WhenInstallingUpdate;

public sealed class ForFailedSwap : UpdateTestBase
{
    [Test]
    public async Task PutsTheOldExeBackAndReportsWhatFailed()
    {
        var error = await Assert.ThrowsAsync<PathTooLongException>(() => Install(failedMoves: 1));

        await Assert.That(error!.Message).IsEqualTo("The name ScrivenerMcp.exe cannot be taken.");
        await Assert.That(File.ReadAllText(Exe)).IsEqualTo("1.0.0");
        await Assert.That(File.Exists(PreviousExe)).IsFalse();
    }

    [Test]
    public async Task ReportsBothErrorsWhenTheOldExeCannotBePutBack()
    {
        var error = await Assert.ThrowsAsync<ScrivenerException>(() => Install(failedMoves: 2));

        await Assert.That(error!.Message).IsEqualTo(
            $"The swap failed (The name ScrivenerMcp.exe cannot be taken.), and the files in {Folder} are not as they were: "
            + "ScrivenerMcp.previous.exe could not be moved back to ScrivenerMcp.exe: The name ScrivenerMcp.exe cannot be taken. "
            + "If ScrivenerMcp.exe is missing, give that name to ScrivenerMcp.previous.exe.");
        var causes = ((AggregateException)error.InnerException!).InnerExceptions;
        await Assert.That(causes.Select(c => c.GetType())).IsEquivalentTo([typeof(PathTooLongException), typeof(IOException)], CollectionOrdering.Matching);
        await Assert.That(File.Exists(Exe)).IsFalse();
        await Assert.That(File.ReadAllText(PreviousExe)).IsEqualTo("1.0.0");
    }

    private Task Install(int failedMoves) =>
        new UpdateInstaller(
            Exe, _ => null, (_, _) => Task.FromResult("1.1.0"), TestParts.Retry, new FailingMoves("ScrivenerMcp.exe", failedMoves))
            .InstallAsync(Version("1.1.0"), FakeGitHub.Zip("1.1.0"), Token);
}