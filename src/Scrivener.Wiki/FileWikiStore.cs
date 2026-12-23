using Scrivener.Core;
using Scrivener.Core.IO;

namespace Scrivener.Wiki;

/// <summary>Wiki jako katalog plików <c>.md</c>. Pliki i katalogi zaczynające się od kropki należą do narzędzia wiki i są pomijane.</summary>
public sealed class FileWikiStore : IWikiStore
{
    private const string Extension = ".md";

    private readonly string root;

    public FileWikiStore(string root)
    {
        this.root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        if (!Directory.Exists(this.root))
        {
            throw new ScrivenerException($"Katalog wiki nie istnieje: {this.root}");
        }
    }

    public IReadOnlyList<string> List()
    {
        var options = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = 0 };
        var result = new List<string>();
        var pending = new Stack<string>([root]);
        while (pending.TryPop(out var directory))
        {
            foreach (var entry in new DirectoryInfo(directory).EnumerateFileSystemInfos("*", options))
            {
                // Dowiązanie może prowadzić poza wiki albo tworzyć pętlę.
                if (entry.Name.StartsWith('.') || entry.LinkTarget is not null)
                {
                    continue;
                }

                if (entry is DirectoryInfo)
                {
                    pending.Push(entry.FullName);
                }
                else if (entry.Name.EndsWith(Extension, StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(Path.GetRelativePath(root, entry.FullName).Replace('\\', '/'));
                }
            }
        }

        result.Sort(StringComparer.OrdinalIgnoreCase);
        return result;
    }

    public WikiArticle Read(string path)
    {
        var (relative, full) = Locate(path);
        return File.Exists(full)
            ? WikiArticle.Parse(relative, SharedFile.ReadAllBytes(full))
            : throw new ScrivenerException($"Nie ma artykułu {relative}. Użyj wiki_list, żeby zobaczyć ścieżki.");
    }

    /// <summary>Jedyna droga od ścieżki podanej przez klienta do pliku: tylko artykuły wewnątrz katalogu wiki.</summary>
    private (string Relative, string Full) Locate(string path)
    {
        var relative = path.Trim().Replace('\\', '/');
        if (!relative.EndsWith(Extension, StringComparison.OrdinalIgnoreCase))
        {
            relative += Extension;
        }

        // Dwukropek na Windows oznacza dysk albo strumień alternatywny.
        var segments = relative.Split('/');
        if (segments.Any(s => s.Trim().Length == 0 || s.StartsWith('.') || s.AsSpan().ContainsAny(':', '\0')))
        {
            throw new ScrivenerException($"Niedozwolona ścieżka artykułu: „{path}”. Podaj ścieżkę względem katalogu wiki, np. Postacie/Ala.md.");
        }

        var full = Path.GetFullPath(Path.Combine([root, .. segments]));
        return PathGuard.IsInside(full, root) && PathGuard.IsReallyInside(full, root)
            ? (relative, full)
            : throw new ScrivenerException($"Artykuł leży poza katalogiem wiki: „{path}”.");
    }
}
