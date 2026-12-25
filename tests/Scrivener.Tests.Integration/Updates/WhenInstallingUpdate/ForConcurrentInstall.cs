using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Updates.Services;

namespace Scrivener.Tests.Integration.Updates.WhenInstallingUpdate;

public sealed class ForConcurrentInstall : UpdateTestBase
{
    [Fact]
    public async Task RefusesTheSecondOne()
    {
        await Installer(file =>
        {
            Assert.Throws<ScrivenerException>(() => Installer().Rollback());
            return File.ReadAllText(file);
        }).InstallAsync(Version("1.1.0"), FakeGitHub.Zip("1.1.0"), Token);

        Assert.Equal("1.1.0", File.ReadAllText(Exe));
    }
}