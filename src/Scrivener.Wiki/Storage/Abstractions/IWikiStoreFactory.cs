using Scrivener.Wiki.Dialects.Abstractions;

namespace Scrivener.Wiki.Storage.Abstractions;

public interface IWikiStoreFactory
{
    /// <summary>Opens the wiki kept in a directory. A directory that does not exist is refused.</summary>
    IWikiStore Open(string root, IWikiDialect dialect);
}