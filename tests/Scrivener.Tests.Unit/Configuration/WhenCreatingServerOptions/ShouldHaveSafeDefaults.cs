using Scrivener.Core.Configuration.Models;

namespace Scrivener.Tests.Unit.Configuration.WhenCreatingServerOptions;

public sealed class ShouldHaveSafeDefaults
{
    [Test]
    public async Task ForEverySetting()
    {
        var options = new ServerOptions();

        await Assert.That(options.AllowWrites).IsFalse();
        await Assert.That(options.AllowManuscriptEdits).IsFalse();
        await Assert.That(options.CheckForUpdates).IsFalse();
        await Assert.That(options.UpdateChannel).IsEqualTo("stable");
        await Assert.That(options.InboxFolderTitle).IsEqualTo("Claude Folder");
        await Assert.That(options.WikiFolderTitle).IsEqualTo("Wiki");
        await Assert.That(options.WikiDialect).IsEqualTo("markdown");
        await Assert.That(options.ProjectRoots).IsEmpty();
    }
}