using Scrivener.Core;

namespace Scrivener.Mcp.Updates;

/// <summary>Wspólna droga aktualizacji dla narzędzia install_update i komendy <c>ScrivenerMcp.exe update</c>.</summary>
internal sealed class Updater(GitHubReleases releases, Func<UpdateInstaller> installer, ReleaseVersion running)
{
    public ReleaseVersion Running => running;

    /// <summary>Najnowsze wydanie z kanału, także gdy nie jest nowsze od działającego; <c>null</c>, gdy kanał jest pusty.</summary>
    public async Task<Release?> FindLatestAsync(ReleaseKind channel, CancellationToken cancellationToken) =>
        (await releases.ListAsync(cancellationToken).ConfigureAwait(false)).FirstOrDefault(r => r.Version.Kind >= channel);

    public async Task<Release> FindAsync(ReleaseVersion version, CancellationToken cancellationToken) =>
        (await releases.ListAsync(cancellationToken).ConfigureAwait(false)).FirstOrDefault(r => r.Version == version)
        ?? throw new ScrivenerException($"Nie ma wydania {version}. Wydania rc i dev znikają po wydaniu wersji stabilnej.");

    /// <summary>Pobiera i instaluje wydanie. Zwraca informację dla autora.</summary>
    public async Task<string> InstallAsync(Release release, CancellationToken cancellationToken)
    {
        var target = installer();
        if (release.Version == target.Installed)
        {
            return $"Wersja {release.Version} jest już zainstalowana. {Restart}";
        }

        var package = await releases.DownloadAsync(release, cancellationToken).ConfigureAwait(false);
        await target.InstallAsync(release.Version, package, cancellationToken).ConfigureAwait(false);
        return $"Zainstalowano wersję {release.Version}. {Restart}\nPoprzednia wersja została jako {target.PreviousPath}. " +
            $"Powrót do niej: uruchom ten plik w terminalu z argumentem {UpdateCommand.RollbackArgument}.";
    }

    public string Rollback()
    {
        var target = installer();
        target.Rollback();
        return $"Przywrócono poprzednią wersję ({target.Installed?.ToString() ?? "numer nieznany"}). {Restart}\n" +
            $"Wersja, z której wracasz, została jako {target.PreviousPath}.";
    }

    /// <summary>Czy wydanie warto zaproponować: jest nowsze, nie czeka na restart i autor się z niego nie wycofał.</summary>
    public bool ShouldOffer(Release release)
    {
        if (!release.Version.IsNewerThan(running))
        {
            return false;
        }

        try
        {
            var target = installer();
            return release.Version != target.Installed && release.Version != target.Previous;
        }
        catch (ScrivenerException)
        {
            // Build deweloperski: instalacja się nie uda, ale informacja o wersji jest prawdziwa.
            return true;
        }
    }

    private const string Restart = "Zacznie działać po całkowitym zamknięciu Claude Desktop (także z zasobnika) i ponownym uruchomieniu.";
}
