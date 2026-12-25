using Scrivener.Core.Project.Models;

namespace Scrivener.Tests.Integration.Project.WhenReadingOpenState;

public sealed class ForLockAndProcess : ProjectAccessTestBase
{
    [Fact]
    public void UsesBoth()
    {
        Assert.Equal(OpenState.Closed, Access().GetOpenState(Fixture.DirectoryPath));
        Assert.Equal(OpenState.ScrivenerRunning, Access(running: true).GetOpenState(Fixture.DirectoryPath));

        File.WriteAllText(Path.Combine(Fixture.DirectoryPath, "Files", "user.lock"), "[General]");
        Assert.Equal(OpenState.Open, Access(running: true).GetOpenState(Fixture.DirectoryPath));
        Assert.Equal(OpenState.Locked, Access().GetOpenState(Fixture.DirectoryPath));
    }
}