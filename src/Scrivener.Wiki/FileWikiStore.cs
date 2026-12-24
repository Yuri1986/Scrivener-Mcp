using Scrivener.Core;
using Scrivener.Core.IO;

namespace Scrivener.Wiki;

/// <summary>Wiki jako katalog plików <c>.md</c>. Pliki i katalogi zaczynające się od kropki należą do narzędzia wiki i są pomijane.</summary>
public sealed class FileWikiStore : IWikiStore
{
    private readonly string root;

    /// <param name="root">Katalog wiki.</param>
    /// <param name="dialect">Składnia linków i tagów; domyślnie zwykły Markdown.</param>
    public FileWikiStore(string root, IWikiDialect? dialect = null)
    {
        Dialect = dialect ?? new MarkdownDialect();
        this.root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        if (!Directory.Exists(this.root))
        {
            throw new ScrivenerException($"Katalog wiki nie istnieje: {this.root}");
        }
    }

    public IWikiDialect Dialect { get; }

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
                else if (entry.Name.EndsWith(WikiPaths.Extension, StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(Path.GetRelativePath(root, entry.FullName).Replace('\\', '/'));
                }
            }
        }

        result.Sort(StringComparer.OrdinalIgnoreCase);
        return result;
    }

    public bool Exists(string path) => File.Exists(WikiPaths.Locate(root, path));

    public WikiArticle Read(string path)
    {
        var relative = WikiPaths.Normalize(path);
        var full = WikiPaths.Locate(root, relative);
        return File.Exists(full)
            ? WikiArticle.Parse(relative, SharedFile.ReadAllBytes(full))
            : throw new ScrivenerException($"Nie ma artykułu {relative}. Użyj wiki_list, żeby zobaczyć ścieżki.");
    }
}
