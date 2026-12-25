using Microsoft.Extensions.Configuration;

using Scrivener.Core.Configuration.Models;

namespace Scrivener.Tests.Integration.Configuration.WhenBindingSettingsFile;

public sealed class ForExampleFile
{
    [Fact]
    public void BindsToOptions()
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