using Microsoft.Extensions.Options;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Mcp.Tools.Services;

namespace Scrivener.Tests.Integration.Updates.WhenCallingInstallTool;

public sealed class ForOtherVersions : UpdateTestBase
{
    [Test]
    [Arguments("1.2.0-rc.1", "outside the")]
    [Arguments("0.9.0", "is not newer")]
    [Arguments("1.0.0", "is not newer")]
    [Arguments("latest", "is not a version number")]
    [Arguments("7.0.0", "There is no release")]
    public async Task RefusesThem(string version, string expected)
    {
        GitHub.Add("1.2.0-rc.1").Add("0.9.0").Add("1.0.0").Add("1.1.0");
        var tool = new UpdateTools(CreateUpdater(), Options.Create(new ServerOptions()));

        await Assert.That((await Assert.ThrowsAsync<ScrivenerException>(() => tool.InstallUpdate(version, Token)))!.Message).Contains(expected);
        await Assert.That(File.ReadAllText(Exe)).IsEqualTo("1.0.0");

        await Assert.That(await tool.InstallUpdate("1.1.0", Token)).Contains("Installed");
    }
}