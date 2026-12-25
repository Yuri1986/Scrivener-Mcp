using Scrivener.Core.Configuration.Models;
using Scrivener.Mcp.Updates.Services;
using Scrivener.Tests.Common.Updates.Services;

namespace Scrivener.Tests.Integration.Updates.WhenRunningUpdateCommand;

public sealed class ForServerArguments : UpdateTestBase
{
    [Fact]
    public void LeavesThemAlone()
    {
        Assert.False(Command().IsRequested);
        Assert.False(Command("--AllowWrites=true").IsRequested);

        UpdateCommand Command(params string[] args) =>
            new(args, new FixedUpdateSettings(new ServerOptions()), new ScriptedUpdaterFactory(token => CreateUpdater(token: token)), new NoPreload());
    }
}