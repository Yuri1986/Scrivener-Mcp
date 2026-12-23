using System.Diagnostics;
using Scrivener.Core.Configuration;
using Scrivener.Core.IO;

namespace Scrivener.Core.Project;

public interface IScrivenerProcessDetector
{
    bool IsRunning();
}

public sealed class ScrivenerProcessDetector : IScrivenerProcessDetector
{
    public bool IsRunning()
    {
        var processes = Process.GetProcessesByName("Scrivener");
        foreach (var process in processes)
        {
            process.Dispose();
        }

        return processes.Length > 0;
    }
}

public enum OpenState
{
    Closed,

    /// <summary>Scrivener działa, ale ten projekt nie ma pliku blokady.</summary>
    ScrivenerRunning,

    /// <summary>
    /// Istnieje <c>Files/user.lock</c>, ale Scrivener tu nie działa: został po awarii albo projekt jest otwarty na innym komputerze.
    /// </summary>
    Locked,

    /// <summary>Istnieje <c>Files/user.lock</c> i Scrivener działa.</summary>
    Open,
}

/// <summary>Granice dostępu do projektów i informacje o ich otoczeniu.</summary>
public sealed class ProjectAccess(ServerOptions options, IScrivenerProcessDetector processes)
{
    /// <summary>Zwraca pełną ścieżkę, jeśli po rozwinięciu dowiązań leży w jednym z <c>ProjectRoots</c>.</summary>
    public string Authorize(string path)
    {
        if (options.ProjectRoots.Count == 0)
        {
            throw new ScrivenerException("Nie skonfigurowano ProjectRoots, więc żaden projekt nie jest dostępny.");
        }

        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        if (!options.ProjectRoots.Any(root => PathGuard.IsReallyInside(full, root)))
        {
            throw new ScrivenerException($"Ścieżka leży poza ProjectRoots: {full}");
        }

        return full;
    }

    public IReadOnlyList<string> FindProjects()
    {
        var enumeration = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
        var result = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        var pending = new Stack<string>(options.ProjectRoots.Select(Path.GetFullPath).Where(Directory.Exists));
        while (pending.TryPop(out var directory))
        {
            if (IsProject(directory))
            {
                result.Add(directory);
                continue;
            }

            foreach (var child in Directory.EnumerateDirectories(directory, "*", enumeration))
            {
                pending.Push(child);
            }
        }

        return [.. result];

        static bool IsProject(string path) =>
            path.EndsWith(".scriv", StringComparison.OrdinalIgnoreCase) && Directory.EnumerateFiles(path, "*.scrivx").Any();
    }

    public OpenState GetOpenState(string projectDirectory) =>
        (File.Exists(Path.Combine(projectDirectory, "Files", "user.lock")), processes.IsRunning()) switch
        {
            (true, true) => OpenState.Open,
            (true, false) => OpenState.Locked,
            (false, true) => OpenState.ScrivenerRunning,
            (false, false) => OpenState.Closed,
        };

    /// <summary>Ostrzeżenia o otoczeniu projektu; żadne nie blokuje odczytu.</summary>
    public static IReadOnlyList<string> GetWarnings(string projectDirectory)
    {
        var warnings = new List<string>();
        if (PathGuard.IsSynchronized(projectDirectory))
        {
            warnings.Add("Projekt leży w folderze synchronizowanym (OneDrive lub Dropbox). Synchronizacja może tworzyć kopie konfliktowe.");
        }

        const FileAttributes recallOnDataAccess = (FileAttributes)0x400000;
        if (Directory.EnumerateFiles(projectDirectory, "*", SearchOption.AllDirectories)
            .Any(f => (File.GetAttributes(f) & (FileAttributes.Offline | recallOnDataAccess)) != 0))
        {
            warnings.Add("Część plików projektu jest tylko w chmurze. Odczyt może trwać dłużej albo się nie udać bez sieci.");
        }

        if (!HasKnownFormat(projectDirectory))
        {
            warnings.Add("Nieznana wersja formatu (Files/version.txt inne niż 23). Format sprawdzono tylko dla Scrivenera 3.1.6.");
        }

        return warnings;
    }

    internal static bool HasKnownFormat(string projectDirectory)
    {
        var version = Path.Combine(projectDirectory, "Files", "version.txt");
        return File.Exists(version) && File.ReadAllText(version).Trim() == "23";
    }

    internal static bool SamePath(string a, string b) => string.Equals(a, b, PathGuard.Comparison);
}
