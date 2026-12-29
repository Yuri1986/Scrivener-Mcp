using System.IO.Abstractions;

using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.IO.Services;
using Scrivener.Wiki.Dialects.Abstractions;
using Scrivener.Wiki.Storage.Abstractions;

namespace Scrivener.Wiki.Storage.Services;

public sealed class FileWikiStoreFactory : IWikiStoreFactory
{
    private readonly IWikiArticleReader _articles;
    private readonly ISharedFileReader _files;
    private readonly WikiPaths _paths;

    private readonly IFileSystem _fileSystem;

    public FileWikiStoreFactory(IWikiArticleReader articles, ISharedFileReader files, WikiPaths paths, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(articles);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(fileSystem);

        _fileSystem = fileSystem;
        _articles = articles;
        _files = files;
        _paths = paths;
    }

    public IWikiStore Open(string root, IWikiDialect dialect) => new FileWikiStore(root, dialect, _articles, _files, _paths, _fileSystem);
}