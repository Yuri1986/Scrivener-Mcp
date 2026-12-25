using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project.WhenAuthorizingProject;

public sealed class ForPathsOutsideRoots : ProjectAccessTestBase
{
    [Fact]
    public void IsRefused()
    {
        var access = Access();

        Assert.Equal(Fixture.DirectoryPath, access.Authorize(Fixture.DirectoryPath));
        Assert.Throws<ScrivenerException>(() => access.Authorize(Path.Combine(Fixture.Root, "..", "other.scriv")));
        Assert.Throws<ScrivenerException>(() => access.Authorize(Fixture.Root + "-neighbor ą"));
        Assert.Throws<ScrivenerException>(() => new ProjectAccess(new ServerOptions(), new FakeProcessDetector(false), TestParts.Guard).Authorize(Fixture.DirectoryPath));
    }

    [Fact]
    public void RefusesLinkLeavingRoot()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Creating links on Windows requires privileges.");
        var root = Directory.CreateDirectory(Path.Combine(Fixture.Root, "allowed")).FullName;
        Directory.CreateSymbolicLink(Path.Combine(root, "link.scriv"), Fixture.DirectoryPath);
        var access = new ProjectAccess(new ServerOptions { ProjectRoots = [root] }, new FakeProcessDetector(false), TestParts.Guard);

        Assert.Throws<ScrivenerException>(() => access.Authorize(Path.Combine(root, "link.scriv")));
        Assert.Empty(access.FindProjects());
    }
}