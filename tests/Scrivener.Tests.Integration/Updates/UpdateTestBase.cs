using Scrivener.Mcp.Updates.Models;
using Scrivener.Mcp.Updates.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Updates.Services;

namespace Scrivener.Tests.Integration.Updates;

public abstract class UpdateTestBase : IDisposable
{
    protected string Folder { get; } = Directory.CreateTempSubdirectory("scrivener mcp łódź ").FullName;
    protected FakeGitHub GitHub { get; } = new();

    protected string Exe => Path.Combine(Folder, "ScrivenerMcp.exe");

    protected string PreviousExe => Path.Combine(Folder, "ScrivenerMcp.previous.exe");

    protected static CancellationToken Token => TestContext.Current!.Execution.CancellationToken;

    protected UpdateTestBase()
    {
        File.WriteAllText(Exe, "1.0.0");
        File.WriteAllText(Path.Combine(Folder, "appsettings.json"), "the author's settings");
    }

    public void Dispose()
    {
        GitHub.Dispose();
        // Windows holds the exe file for a moment after the process ends.
        TestParts.Retry.Run(() => Directory.Delete(Folder, recursive: true));
        GC.SuppressFinalize(this);
    }

    private protected static ReleaseVersion Version(string text) => ReleaseVersion.Parse(text);

    private protected UpdateInstaller Installer(Func<string, string>? run = null, string? path = null) => new(
        path ?? Exe, file => ReleaseVersion.TryParse(File.ReadAllText(file)), (file, _) => Task.FromResult((run ?? File.ReadAllText)(file)), TestParts.Retry, TestParts.FileSystem);

    private protected Updater CreateUpdater(string running = "1.0.0") => CreateUpdater(UpdateOptions.Default, running);

    private protected Updater CreateUpdater(UpdateOptions options, string running = "1.0.0") => new(
        new GitHubReleases(options.Token, new HttpClient(GitHub, disposeHandler: false)),
        () => Installer(),
        Version(running),
        new Lazy<UpdateChannel>(() => UpdateChannel.Parse(options.Channel)));

    protected string[] Files() => [.. Directory.GetFiles(Folder).Select(f => Path.GetFileName(f)).Order(StringComparer.Ordinal)];
}