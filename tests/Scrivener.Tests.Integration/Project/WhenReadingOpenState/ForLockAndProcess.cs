using Scrivener.Core.Project.Models;

namespace Scrivener.Tests.Integration.Project.WhenReadingOpenState;

public sealed class ForLockAndProcess : ProjectAccessTestBase
{
    [Test]
    public async Task UsesBoth()
    {
        await Assert.That(Access().GetOpenState(Fixture.DirectoryPath)).IsEqualTo(OpenState.Closed);
        await Assert.That(Access(running: true).GetOpenState(Fixture.DirectoryPath)).IsEqualTo(OpenState.ScrivenerRunning);

        File.WriteAllText(Path.Combine(Fixture.DirectoryPath, "Files", "user.lock"), "[General]");
        await Assert.That(Access(running: true).GetOpenState(Fixture.DirectoryPath)).IsEqualTo(OpenState.Open);
        await Assert.That(Access().GetOpenState(Fixture.DirectoryPath)).IsEqualTo(OpenState.Locked);
    }
}