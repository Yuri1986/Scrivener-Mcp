using Microsoft.Extensions.Options;

using ModelContextProtocol;

using Scrivener.Core.Configuration.Models;
using Scrivener.Mcp.Tools.Services;

namespace Scrivener.Tests.Integration.Updates.WhenCallingInstallTool;

public sealed class ForOtherVersions : UpdateTestBase
{
    [Theory]
    [InlineData("1.2.0-rc.1", "outside the")]
    [InlineData("0.9.0", "is not newer")]
    [InlineData("1.0.0", "is not newer")]
    [InlineData("latest", "is not a version number")]
    [InlineData("7.0.0", "There is no release")]
    public async Task RefusesThem(string version, string expected)
    {
        GitHub.Add("1.2.0-rc.1").Add("0.9.0").Add("1.0.0").Add("1.1.0");
        var tool = new UpdateTools(CreateUpdater(), Options.Create(new ServerOptions()));

        Assert.Contains(expected, (await Assert.ThrowsAsync<McpException>(() => tool.InstallUpdate(version, Token))).Message, StringComparison.Ordinal);
        Assert.Equal("1.0.0", File.ReadAllText(Exe));

        Assert.Contains("Installed", await tool.InstallUpdate("1.1.0", Token), StringComparison.Ordinal);
    }
}