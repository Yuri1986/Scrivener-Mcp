using Scrivener.Core;
using Scrivener.Core.Configuration;
using Scrivener.Core.Project;
using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Core;

public sealed class ProjectAccessTests : IDisposable
{
    private readonly TestProject files = new();

    public void Dispose() => files.Dispose();

    private ProjectAccess Access(bool running = false) => new(files.Options, new FakeProcessDetector(running));

    [Fact]
    public void FindProjects_FindsFixture() => Assert.Equal([files.DirectoryPath], Access().FindProjects());

    [Fact]
    public void Authorize_OutsideRoots_IsRefused()
    {
        var access = Access();

        Assert.Equal(files.DirectoryPath, access.Authorize(files.DirectoryPath));
        Assert.Throws<ScrivenerException>(() => access.Authorize(Path.Combine(files.Root, "..", "other.scriv")));
        Assert.Throws<ScrivenerException>(() => access.Authorize(files.Root + "-neighbor ą"));
        Assert.Throws<ScrivenerException>(() => new ProjectAccess(new ServerOptions(), new FakeProcessDetector(false)).Authorize(files.DirectoryPath));
    }

    [Fact]
    public void Authorize_LinkLeavingRoot_IsRefused()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Creating links on Windows requires privileges.");
        var root = Directory.CreateDirectory(Path.Combine(files.Root, "allowed")).FullName;
        Directory.CreateSymbolicLink(Path.Combine(root, "link.scriv"), files.DirectoryPath);
        var access = new ProjectAccess(new ServerOptions { ProjectRoots = [root] }, new FakeProcessDetector(false));

        Assert.Throws<ScrivenerException>(() => access.Authorize(Path.Combine(root, "link.scriv")));
        Assert.Empty(access.FindProjects());
    }

    [Fact]
    public void OpenState_UsesLockAndProcess()
    {
        Assert.Equal(OpenState.Closed, Access().GetOpenState(files.DirectoryPath));
        Assert.Equal(OpenState.ScrivenerRunning, Access(running: true).GetOpenState(files.DirectoryPath));

        File.WriteAllText(Path.Combine(files.DirectoryPath, "Files", "user.lock"), "[General]");
        Assert.Equal(OpenState.Open, Access(running: true).GetOpenState(files.DirectoryPath));
        Assert.Equal(OpenState.Locked, Access().GetOpenState(files.DirectoryPath));
    }

    [Fact]
    public void Warnings_ReportUnknownFormatAndSync()
    {
        Assert.Empty(ProjectAccess.GetWarnings(files.DirectoryPath));

        var synced = Path.Combine(files.Root, "OneDrive - Personal", "P.scriv");
        Directory.CreateDirectory(synced);
        Assert.Equal(2, ProjectAccess.GetWarnings(synced).Count);
    }

    [WindowsOnlyFact]
    public void ProcessDetector_WorksOnWindows() => Assert.False(new ScrivenerProcessDetector().IsRunning());
}
