using Scrivener.Core.Configuration.Models;
using Scrivener.Mcp.Updates.Services;
using Scrivener.Tests.Common.Updates.Services;

namespace Scrivener.Tests.Integration.Updates.WhenRunningUpdateCommand;

public sealed class ForServerArguments : UpdateTestBase
{
    [Test]
    public async Task LeavesThemAlone()
    {
        await Assert.That(Command().IsRequested).IsFalse();
        await Assert.That(Command("--AllowWrites=true").IsRequested).IsFalse();

        UpdateCommand Command(params string[] args) =>
            new(args, new FixedUpdateSettings(new ServerOptions()), new ScriptedUpdaterFactory(token => CreateUpdater(token: token)), new NoPreload());
    }
}