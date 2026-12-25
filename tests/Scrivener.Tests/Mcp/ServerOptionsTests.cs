using Microsoft.Extensions.Configuration;

using Scrivener.Core.Configuration.Models;


namespace Scrivener.Tests.Mcp;

public class ServerOptionsTests
{
    [Fact]
    public void Defaults_AreSafe()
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

    [Fact]
    public void ExampleSettingsFile_BindsToOptions()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.example.json");
        var configuration = new ConfigurationBuilder().AddJsonFile(path).Build();

        var options = configuration.Get<ServerOptions>();

        Assert.NotNull(options);
        Assert.False(options.AllowWrites);
        Assert.False(options.CheckForUpdates);
        Assert.Equal("stable", options.UpdateChannel);
        Assert.Equal(["C:\\Writing"], options.ProjectRoots);
        Assert.Equal("Claude Folder", options.InboxFolderTitle);
    }
}