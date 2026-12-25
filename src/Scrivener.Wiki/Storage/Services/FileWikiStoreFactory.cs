using Scrivener.Wiki.Dialects.Abstractions;
using Scrivener.Wiki.Storage.Abstractions;

namespace Scrivener.Wiki.Storage.Services;

public sealed class FileWikiStoreFactory : IWikiStoreFactory
{
    private readonly IWikiArticleReader _articles;

    public FileWikiStoreFactory(IWikiArticleReader articles)
    {
        ArgumentNullException.ThrowIfNull(articles);

        _articles = articles;
    }

    public IWikiStore Open(string root, IWikiDialect dialect) => new FileWikiStore(root, dialect, _articles);
}