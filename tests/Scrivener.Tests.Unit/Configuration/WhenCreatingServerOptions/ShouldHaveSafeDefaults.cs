using Scrivener.Core.Configuration.Models;

namespace Scrivener.Tests.Unit.Configuration.WhenCreatingServerOptions;

public sealed class ShouldHaveSafeDefaults
{
    [Fact]
    public void ForEverySetting()
    {
        var options = new ServerOptions();

        Assert.False(options.AllowWrites);
        Assert.False(options.CheckForUpdates);
        Assert.Equal("stable", options.UpdateChannel);
        Assert.Equal("Claude Folder", options.InboxFolderTitle);
        Assert.Equal("Wiki", options.WikiFolderTitle);
        Assert.Equal("markdown", options.WikiDialect);
        Assert.Empty(options.ProjectRoots);
    }
}