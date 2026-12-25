using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;
using Scrivener.Wiki.Storage.Abstractions;

namespace Scrivener.Tests.Integration.Storage;

public abstract class WikiReadingTestBase : IDisposable
{
    protected string Temporary { get; } = Path.Combine(Path.GetTempPath(), "ScrivenerMcpTests", "Wiki ż " + Guid.NewGuid().ToString("N"));

    protected WikiReadingTestBase() => Directory.CreateDirectory(Temporary);

    public void Dispose()
    {
        Directory.Delete(Temporary, recursive: true);
        GC.SuppressFinalize(this);
    }

    protected static string Folder(string dialect) => Path.Combine(TestProject.FixturesDirectory, "wiki", dialect);

    protected static IWikiStore Store(string dialect) => TestParts.Wiki(Folder(dialect));

    protected (string Root, string Outside) PrepareOutside()
    {
        var root = Directory.CreateDirectory(Path.Combine(Temporary, "wiki")).FullName;
        var outside = Directory.CreateDirectory(Path.Combine(Temporary, "outside")).FullName;
        File.WriteAllText(Path.Combine(outside, "secret.md"), "secret", Encoding.UTF8);
        return (root, outside);
    }

    protected static void AssertOutsideIsRefused(string root, params string[] paths)
    {
        var store = TestParts.Wiki(root);
        Assert.Empty(store.List());
        Assert.All(paths, p => Assert.Contains(
            "outside the wiki directory", Assert.Throws<ScrivenerException>(() => store.Read(p)).Message, StringComparison.Ordinal));
    }
}