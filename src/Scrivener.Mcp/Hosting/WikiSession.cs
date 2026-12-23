using Microsoft.Extensions.Options;
using Scrivener.Core;
using Scrivener.Core.Configuration;
using Scrivener.Core.IO;
using Scrivener.Wiki;

namespace Scrivener.Mcp.Hosting;

/// <summary>Wiki z konfiguracji. Błąd ustawień zgłasza dopiero użyte narzędzie, żeby nie blokować pracy z projektem.</summary>
public sealed class WikiSession(IOptions<ServerOptions> options)
{
    public T Use<T>(Func<IWikiStore, IWikiDialect, T> operation) => ProjectSession.Guard(() =>
        string.IsNullOrWhiteSpace(options.Value.WikiRoot)
            ? throw new ScrivenerException("Nie skonfigurowano WikiRoot, więc wiki nie jest dostępna.")
            : operation(new FileWikiStore(options.Value.WikiRoot), WikiDialects.Get(options.Value.WikiDialect)));

    public IReadOnlyList<string> Warnings()
    {
        if (options.Value.WikiRoot is not { } root || string.IsNullOrWhiteSpace(root))
        {
            return [];
        }

        var warnings = new List<string>();
        try
        {
            _ = new FileWikiStore(root);
            WikiDialects.Get(options.Value.WikiDialect);
        }
        catch (ScrivenerException e)
        {
            warnings.Add(e.Message);
        }

        if (PathGuard.IsSynchronized(Path.GetFullPath(root)))
        {
            warnings.Add("Wiki leży w folderze synchronizowanym (OneDrive lub Dropbox). Synchronizacja może tworzyć własne kopie konfliktowe.");
        }

        return warnings;
    }
}
