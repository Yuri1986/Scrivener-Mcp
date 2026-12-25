using Scrivener.Core.IO.Abstractions;
using Scrivener.Wiki.Dialects.Abstractions;
using Scrivener.Wiki.Storage.Abstractions;

namespace Scrivener.Wiki.Storage.Services;

public sealed class FileWikiStoreFactory : IWikiStoreFactory
{
    private readonly IWikiArticleReader _articles;
    private readonly ISharedFileReader _files;
    private readonly IWikiPaths _paths;

    public FileWikiStoreFactory(IWikiArticleReader articles, ISharedFileReader files, IWikiPaths paths)
    {
        ArgumentNullException.ThrowIfNull(articles);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(paths);

        _articles = articles;
        _files = files;
        _paths = paths;
    }

    public IWikiStore Open(string root, IWikiDialect dialect) => new FileWikiStore(root, dialect, _articles, _files, _paths);
}