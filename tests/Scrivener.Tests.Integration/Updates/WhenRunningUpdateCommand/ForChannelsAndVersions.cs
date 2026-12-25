using Scrivener.Core.Configuration.Models;
using Scrivener.Mcp.Updates.Services;
using Scrivener.Tests.Common.Updates.Services;

namespace Scrivener.Tests.Integration.Updates.WhenRunningUpdateCommand;

public sealed class ForChannelsAndVersions : UpdateTestBase
{
    [Test]
    public async Task UpdatesAndRollsBackRegardlessOfSettings()
    {
        GitHub.Add("1.1.0").Add("1.2.0-rc.1");
        var channel = "stable";

        await Assert.That((await Run("update", "--check"), File.ReadAllText(Exe))).IsEqualTo((0, "1.0.0"));
        await Assert.That((await Run("update"), File.ReadAllText(Exe))).IsEqualTo((0, "1.1.0"));
        await Assert.That((await Run("rollback"), File.ReadAllText(Exe))).IsEqualTo((0, "1.0.0"));
        await Assert.That((await Run("update", "--channel", "rc"), File.ReadAllText(Exe))).IsEqualTo((0, "1.2.0-rc.1"));
        await Assert.That((await Run("rollback"), File.ReadAllText(Exe))).IsEqualTo((0, "1.0.0"));
        channel = "rc";
        await Assert.That((await Run("update"), File.ReadAllText(Exe))).IsEqualTo((0, "1.2.0-rc.1"));
        await Assert.That((await Run("update", "1.1.0"), File.ReadAllText(Exe))).IsEqualTo((0, "1.1.0"));
        await Assert.That(await Run("update", "2.0.0")).IsEqualTo(1);
        await Assert.That(await Run("update", "--channel", "nightly")).IsEqualTo(1);
        await Assert.That(await Run("update", "--channel")).IsEqualTo(2);
        await Assert.That(await Run("update", "1.1.0", "--channel", "rc")).IsEqualTo(2);
        await Assert.That(File.ReadAllText(Exe)).IsEqualTo("1.1.0");

        async Task<int> Run(params string[] args)
        {
            var command = new UpdateCommand(
                args, new FixedUpdateSettings(new ServerOptions { UpdateChannel = channel }), new ScriptedUpdaterFactory(token => CreateUpdater(token: token)), new NoPreload());
            await Assert.That(command.IsRequested).IsTrue();
            return await command.RunAsync(TextWriter.Null, Token);
        }
    }
}