namespace Scrivener.Core.IO;

/// <summary>Porównywanie ścieżek i pilnowanie, żeby nie wyszły poza dozwolony katalog.</summary>
public static class PathGuard
{
    public static readonly StringComparison Comparison =
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    private static readonly string[] OneDriveVariables = ["OneDrive", "OneDriveConsumer", "OneDriveCommercial"];

    /// <summary>Czy po rozwinięciu dowiązań ścieżka leży w katalogu <paramref name="root"/> albo jest nim samym.</summary>
    public static bool IsReallyInside(string path, string root) =>
        IsInside(ResolveLinks(Path.GetFullPath(path)), ResolveLinks(Path.GetFullPath(root)));

    /// <summary>Porównanie samych ścieżek, bez rozwijania dowiązań.</summary>
    public static bool IsInside(string path, string root)
    {
        root = Path.TrimEndingDirectorySeparator(root);
        return path.Equals(root, Comparison)
            || path.StartsWith(Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar, Comparison);
    }

    public static bool IsSynchronized(string path) =>
        path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Any(s => s.StartsWith("OneDrive", StringComparison.OrdinalIgnoreCase) || s.StartsWith("Dropbox", StringComparison.OrdinalIgnoreCase))
        || OneDriveVariables
            .Select(Environment.GetEnvironmentVariable)
            .Any(root => !string.IsNullOrEmpty(root) && IsInside(path, Path.GetFullPath(root)));

    private static string ResolveLinks(string path)
    {
        var root = Path.GetPathRoot(path) ?? "";
        var resolved = root;
        foreach (var segment in path[root.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            resolved = Path.Combine(resolved, segment);
            FileSystemInfo entry = Directory.Exists(resolved) ? new DirectoryInfo(resolved) : new FileInfo(resolved);
            if (entry is { LinkTarget: not null } link)
            {
                resolved = link.ResolveLinkTarget(returnFinalTarget: true)?.FullName ?? resolved;
            }
        }

        return Path.TrimEndingDirectorySeparator(resolved);
    }
}
