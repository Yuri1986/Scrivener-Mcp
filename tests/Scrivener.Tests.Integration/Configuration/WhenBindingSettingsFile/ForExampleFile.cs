using Microsoft.Extensions.Configuration;

using Scrivener.Core.Configuration.Models;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Configuration.WhenBindingSettingsFile;

public sealed class ForExampleFile
{
    [Test]
    public async Task BindsToOptions()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.example.json");
        var configuration = new ConfigurationBuilder().AddJsonFile(path).Build();

        var options = configuration.Get<ServerOptions>();

        await Assert.That(options).IsNotNull();
        await Assert.That(options.AllowWrites).IsFalse();
        await Assert.That(options.AllowManuscriptEdits).IsFalse();
        await Assert.That(options.CheckForUpdates).IsFalse();
        await Assert.That(options.UpdateChannel).IsEqualTo("stable");
        await Assert.That(options.ProjectRoots).IsEquivalentTo(["C:\\Writing"], CollectionOrdering.Matching);
        await Assert.That(options.InboxFolderTitle).IsEqualTo("Claude Folder");
    }
}