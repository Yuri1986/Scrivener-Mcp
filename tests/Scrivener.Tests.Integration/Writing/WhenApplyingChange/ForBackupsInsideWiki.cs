using Scrivener.Core.Configuration.Models;
using Scrivener.Core.Writing.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Integration.Exchange;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

public sealed class ForBackupsInsideWiki : WikiExchangeTestBase
{
    [Test]
    public async Task AreRefused()
    {
        var options = new ServerOptions { ProjectRoots = [Fixture.Root], AllowWrites = true, WikiRoot = Root, BackupDirectory = Path.Combine(Root, "backups") };
        var inside = new TestServices(options).Get<ProjectWriter>();

        await Refused("BackupDirectory", () => inside.UndoLast(Opened));
    }
}