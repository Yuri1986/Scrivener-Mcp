using Scrivener.Core.Configuration.Models;
using Scrivener.Mcp.Updates.Services;
using Scrivener.Tests.Common.Updates.Services;

namespace Scrivener.Tests.Integration.Updates.WhenRunningUpdateCommand;

public sealed class ForChannelsAndVersions : UpdateTestBase
{
    [Fact]
    public async Task UpdatesAndRollsBackRegardlessOfSettings()
    {
        GitHub.Add("1.1.0").Add("1.2.0-rc.1");
        var channel = "stable";

        Assert.Equal((0, "1.0.0"), (await Run("update", "--check"), File.ReadAllText(Exe)));
        Assert.Equal((0, "1.1.0"), (await Run("update"), File.ReadAllText(Exe)));
        Assert.Equal((0, "1.0.0"), (await Run("rollback"), File.ReadAllText(Exe)));
        Assert.Equal((0, "1.2.0-rc.1"), (await Run("update", "--channel", "rc"), File.ReadAllText(Exe)));
        Assert.Equal((0, "1.0.0"), (await Run("rollback"), File.ReadAllText(Exe)));
        channel = "rc";
        Assert.Equal((0, "1.2.0-rc.1"), (await Run("update"), File.ReadAllText(Exe)));
        Assert.Equal((0, "1.1.0"), (await Run("update", "1.1.0"), File.ReadAllText(Exe)));
        Assert.Equal(1, await Run("update", "2.0.0"));
        Assert.Equal(1, await Run("update", "--channel", "nightly"));
        Assert.Equal(2, await Run("update", "--channel"));
        Assert.Equal(2, await Run("update", "1.1.0", "--channel", "rc"));
        Assert.Equal("1.1.0", File.ReadAllText(Exe));

        async Task<int> Run(params string[] args)
        {
            var command = new UpdateCommand(
                args, new FixedUpdateSettings(new ServerOptions { UpdateChannel = channel }), new ScriptedUpdaterFactory(token => CreateUpdater(token: token)), new NoPreload());
            Assert.True(command.IsRequested);
            return await command.RunAsync(TextWriter.Null, Token);
        }
    }
}