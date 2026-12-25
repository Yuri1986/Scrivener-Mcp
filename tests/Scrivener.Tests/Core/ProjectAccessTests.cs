using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Core;

public sealed class ProjectAccessTests : IDisposable
{
    private readonly TestProject _files = new();

    public void Dispose() => _files.Dispose();

    private ProjectAccess Access(bool running = false) => new(_files.Options, new FakeProcessDetector(running), TestParts.Guard);

    [Fact]
    public void FindProjects_FindsFixture() => Assert.Equal([_files.DirectoryPath], Access().FindProjects());

    [Fact]
    public void Authorize_OutsideRoots_IsRefused()
    {
        var access = Access();

        Assert.Equal(_files.DirectoryPath, access.Authorize(_files.DirectoryPath));
        Assert.Throws<ScrivenerException>(() => access.Authorize(Path.Combine(_files.Root, "..", "other.scriv")));
        Assert.Throws<ScrivenerException>(() => access.Authorize(_files.Root + "-neighbor ą"));
        Assert.Throws<ScrivenerException>(() => new ProjectAccess(new ServerOptions(), new FakeProcessDetector(false), TestParts.Guard).Authorize(_files.DirectoryPath));
    }

    [Fact]
    public void Authorize_LinkLeavingRoot_IsRefused()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Creating links on Windows requires privileges.");
        var root = Directory.CreateDirectory(Path.Combine(_files.Root, "allowed")).FullName;
        Directory.CreateSymbolicLink(Path.Combine(root, "link.scriv"), _files.DirectoryPath);
        var access = new ProjectAccess(new ServerOptions { ProjectRoots = [root] }, new FakeProcessDetector(false), TestParts.Guard);

        Assert.Throws<ScrivenerException>(() => access.Authorize(Path.Combine(root, "link.scriv")));
        Assert.Empty(access.FindProjects());
    }

    [Fact]
    public void OpenState_UsesLockAndProcess()
    {
        Assert.Equal(OpenState.Closed, Access().GetOpenState(_files.DirectoryPath));
        Assert.Equal(OpenState.ScrivenerRunning, Access(running: true).GetOpenState(_files.DirectoryPath));

        File.WriteAllText(Path.Combine(_files.DirectoryPath, "Files", "user.lock"), "[General]");
        Assert.Equal(OpenState.Open, Access(running: true).GetOpenState(_files.DirectoryPath));
        Assert.Equal(OpenState.Locked, Access().GetOpenState(_files.DirectoryPath));
    }

    [Fact]
    public void Warnings_ReportUnknownFormatAndSync()
    {
        Assert.Empty(Access().GetWarnings(_files.DirectoryPath));

        var synced = Path.Combine(_files.Root, "OneDrive - Personal", "P.scriv");
        Directory.CreateDirectory(synced);
        Assert.Equal(2, Access().GetWarnings(synced).Count);
    }

    [WindowsOnlyFact]
    public void ProcessDetector_WorksOnWindows() => Assert.False(new ScrivenerProcessDetector().IsRunning());
}