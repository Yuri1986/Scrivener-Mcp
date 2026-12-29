using System.IO.Abstractions;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Common.Models;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.IO.Services;
using Scrivener.Wiki.Dialects.Abstractions;
using Scrivener.Wiki.Storage.Abstractions;
using Scrivener.Wiki.Storage.Models;

namespace Scrivener.Wiki.Storage.Services;

/// <summary>A wiki as a directory of <c>.md</c> files. Files and directories starting with a dot belong to the wiki tool and are skipped.</summary>
public sealed class FileWikiStore : IWikiStore
{
    private readonly string _root;

    private readonly IWikiArticleReader _articles;
    private readonly ISharedFileReader _files;
    private readonly IWikiPaths _paths;
    private readonly IFileSystem _fileSystem;

    /// <param name="root">Wiki directory.</param>
    /// <param name="dialect">Syntax of links and tags.</param>
    /// <param name="articles">Reader of the articles' files.</param>
    /// <param name="files">Reads files that another program may have open.</param>
    /// <param name="paths">The grammar of article paths.</param>
    /// <param name="fileSystem">The file system the wiki lies in.</param>
    public FileWikiStore(string root, IWikiDialect dialect, IWikiArticleReader articles, ISharedFileReader files, IWikiPaths paths, IFileSystem fileSystem)
    {
        _fileSystem = fileSystem;
        _files = files;
        _paths = paths;
        Dialect = dialect;
        _articles = articles;
        _root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        if (!_fileSystem.Directory.Exists(_root))
        {
            throw new ScrivenerException($"The wiki directory does not exist: {_root}");
        }
    }

    public IWikiDialect Dialect { get; }

    public IReadOnlyList<string> List() => Files(name => name.EndsWith(WikiPaths.Extension, StringComparison.OrdinalIgnoreCase));

    public IReadOnlyList<string> Images() => Files(_paths.IsImage);

    public byte[]? ReadImage(string path, long maxBytes)
    {
        try
        {
            var full = _paths.LocateImage(_root, path);
            return _fileSystem.FileInfo.New(full) is { Exists: true } file && file.Length <= maxBytes ? _files.ReadAllBytes(full) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ScrivenerException)
        {
            return null;
        }
    }

    private List<string> Files(Func<string, bool> matches)
    {
        var options = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = 0 };
        var result = new List<string>();
        var pending = new Stack<string>([_root]);
        while (pending.TryPop(out var directory))
        {
            foreach (var entry in _fileSystem.DirectoryInfo.New(directory).EnumerateFileSystemInfos("*", options))
            {
                // A link may lead outside the wiki or form a loop.
                if (entry.Name.StartsWith('.') || entry.LinkTarget is not null)
                {
                    continue;
                }

                if (entry is IDirectoryInfo)
                {
                    pending.Push(entry.FullName);
                }
                else if (matches(entry.Name))
                {
                    result.Add(Path.GetRelativePath(_root, entry.FullName).Replace('\\', '/'));
                }
            }
        }

        result.Sort(StringComparer.OrdinalIgnoreCase);
        return result;
    }

    public bool Exists(string path) => _fileSystem.File.Exists(_paths.Locate(_root, path));

    public WikiArticle Read(string path)
    {
        var relative = _paths.Normalize(path);
        var full = _paths.Locate(_root, relative);
        return _fileSystem.File.Exists(full)
            ? _articles.Parse(relative, _files.ReadAllBytes(full))
            : throw new ScrivenerException($"There is no article {relative}. Use {ToolNames.WikiList} to see the paths.");
    }
}