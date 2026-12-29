
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Common.Project.Services;

/// <summary>A copy of the fixture in a temporary directory with a space and Polish characters in the path.</summary>
public sealed class TestProject : IDisposable
{
    public const string Scene1 = "021E7A6D-B6AC-4B12-926C-90E27256A828";
    public const string Scene2 = "3B3CFE0F-DEA0-4C4A-866A-FF9E9DD83354";
    public const string Scene3 = "01D7A3A1-9D69-4DE1-BC9C-CA51743BD569";
    public const string Scene3A = "AAD2C6FF-9E97-4643-9EE7-A18D03FDFD59";

    public TestProject()
    {
        Root = Path.Combine(Path.GetTempPath(), "ScrivenerMcpTests", "Sources Źż " + Guid.NewGuid().ToString("N"));
        DirectoryPath = Path.Combine(Root, "Przykład Testowy.scriv");
        var source = Path.Combine(FixturesDirectory, "Przykład Testowy.scriv");
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(DirectoryPath, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
    }

    public static string FixturesDirectory => Path.Combine(RepositoryRoot(), "tests", "fixtures");

    public string Root { get; }

    public string DirectoryPath { get; }

    public string ScrivxPath => Path.Combine(DirectoryPath, "Przykład Testowy.scrivx");

    /// <summary>Where the tests keep the server's backups and change journal: next to the project, never inside it.</summary>
    public string BackupDirectory => Path.Combine(Root, "backups");

    public ServerOptions Options => new() { ProjectRoots = [Root] };

    /// <summary>Options that allow writes, with backups next to the project and, when given, a wiki.</summary>
    public ServerOptions WritableOptions(string? wikiRoot = null) =>
        new() { ProjectRoots = [Root], AllowWrites = true, BackupDirectory = BackupDirectory, WikiRoot = wikiRoot };

    /// <summary>Options that also allow editing the text of the manuscript.</summary>
    public ServerOptions ManuscriptOptions() =>
        new() { ProjectRoots = [Root], AllowWrites = true, AllowManuscriptEdits = true, BackupDirectory = BackupDirectory };

    /// <summary>
    /// Creates the data directory of every binder item. Scrivener creates one for an empty document too, but git does not
    /// store empty directories, so the integrity check would report them as missing.
    /// </summary>
    public void CreateEmptyDataFolders()
    {
        foreach (var item in Open().ItemsWithTrash().Where(i => i.Parent is not null))
        {
            Directory.CreateDirectory(DataFile(item.Id, ""));
        }
    }

    public ScrivenerProject Open() => TestParts.Loader.Open(DirectoryPath);

    public string DataFile(string id, string name) => Path.Combine(DirectoryPath, "Files", "Data", id, name);

    public void Dispose() => Directory.Delete(Root, recursive: true);

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ScrivenerMcp.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("The repository directory was not found.");
    }
}