using System.Text.RegularExpressions;

namespace Scrivener.Core.IO;

/// <summary>Jedyna droga od ścieżki do pliku wiki: artykuły <c>.md</c> i, tylko do odczytu, obrazy wewnątrz katalogu wiki.</summary>
public static partial class WikiPaths
{
    public const string Extension = ".md";

    private static readonly string[] ImageExtensions = [".png", ".jpg", ".jpeg"];

    /// <summary>Początek ścieżki pliku wiki w zestawie zmian. Pozostałe ścieżki są względem folderu projektu.</summary>
    public const string Prefix = "wiki:";

    /// <summary>Ścieżka względna z ukośnikami <c>/</c> i rozszerzeniem <c>.md</c>.</summary>
    public static string Normalize(string path)
    {
        var relative = path.Trim().Replace('\\', '/');
        if (!relative.EndsWith(Extension, StringComparison.OrdinalIgnoreCase))
        {
            relative += Extension;
        }

        return Checked(relative, path);
    }

    public static bool IsImage(string path) => ImageExtensions.Any(e => path.EndsWith(e, StringComparison.OrdinalIgnoreCase));

    private static string Checked(string relative, string path)
    {
        // Nazwy z kropką na początku należą do narzędzia wiki. Dwukropek na Windows oznacza dysk albo strumień alternatywny.
        return relative.Split('/').Any(s => s.Trim().Length == 0 || s.StartsWith('.') || s.AsSpan().ContainsAny(':', '\0'))
            ? throw new ScrivenerException($"Niedozwolona ścieżka artykułu: „{path}”. Podaj ścieżkę względem katalogu wiki, np. Postacie/Ala.md.")
            : relative;
    }

    /// <summary>Sprawdza nazwy nowego pliku: muszą działać na Windows, niezależnie od systemu, na którym działa serwer.</summary>
    public static string ForNewFile(string path)
    {
        var relative = Normalize(path);
        return relative.Split('/').Any(s => ForbiddenCharacters().IsMatch(s) || s != s.Trim() || s.EndsWith('.') || ReservedName().IsMatch(s))
            ? throw new ScrivenerException($"Windows nie pozwala na taką nazwę pliku lub folderu: „{path}”.")
            : relative;
    }

    /// <summary>Nazwa pliku z tytułu; niedozwolone znaki zastępuje łącznik.</summary>
    public static string FileName(string title)
    {
        var name = ForbiddenCharacters().Replace(title, "-").Trim().TrimStart('.').TrimEnd('.', ' ');
        return (name.Length == 0 || ReservedName().IsMatch(name) ? "_" + name : name) + Extension;
    }

    /// <summary>Pełna ścieżka pliku. Odrzuca wszystko, co po rozwinięciu dowiązań leży poza <paramref name="root"/>.</summary>
    public static string Locate(string root, string relative) => Resolve(root, Normalize(relative));

    /// <summary>Pełna ścieżka obrazu, z tymi samymi ograniczeniami co dla artykułu.</summary>
    public static string LocateImage(string root, string relative) => IsImage(relative)
        ? Resolve(root, Checked(relative, relative))
        : throw new ScrivenerException($"To nie jest obraz PNG ani JPEG: „{relative}”.");

    private static string Resolve(string root, string relative)
    {
        var top = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        var full = Path.GetFullPath(Path.Combine([top, .. relative.Split('/')]));
        return PathGuard.IsInside(full, top) && PathGuard.IsReallyInside(full, top)
            ? full
            : throw new ScrivenerException($"Plik leży poza katalogiem wiki: „{relative}”.");
    }

    [GeneratedRegex(@"[<>:""/\\|?*\x00-\x1F]")]
    private static partial Regex ForbiddenCharacters();

    [GeneratedRegex(@"^(?:CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])(?:\.|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ReservedName();
}
