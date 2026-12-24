namespace Scrivener.Core.Configuration;

/// <summary>
/// Konfiguracja serwera: <c>appsettings.json</c> obok exe oraz zmienne środowiskowe
/// z prefiksem <c>SCRIVENERMCP_</c> (np. <c>SCRIVENERMCP_AllowWrites=true</c>).
/// </summary>
public sealed class ServerOptions
{
    /// <summary>Katalogi, w których wolno szukać i otwierać projekty. Poza nimi odmowa.</summary>
    public IList<string> ProjectRoots { get; init; } = [];

    /// <summary>Czy zapisy są w ogóle dozwolone. Domyślnie nie.</summary>
    public bool AllowWrites { get; init; }

    /// <summary>Tytuł folderu w binderze (poza Draft) na nowe strony od Claude.</summary>
    public string InboxFolderTitle { get; init; } = "Od Claude";

    /// <summary>Katalog kopii zapasowych; pusty = domyślny w %LOCALAPPDATA%\ScrivenerMcp\backups.</summary>
    public string? BackupDirectory { get; init; }

    /// <summary>Limit znaków odpowiedzi; dłuższe wyniki są stronicowane.</summary>
    public int MaxResultChars { get; init; } = 40_000;

    /// <summary>Katalog wiki; jedyny katalog poza projektem z dostępem do plików .md.</summary>
    public string? WikiRoot { get; init; }

    /// <summary><c>markdown</c> (domyślnie) lub nazwa dialektu, np. <c>wikilinks</c>.</summary>
    public string WikiDialect { get; init; } = "markdown";

    /// <summary>Tytuł folderu w binderze (poza Draft) na artykuły z wiki.</summary>
    public string WikiFolderTitle { get; init; } = "Wiki";

    /// <summary>Czy serwer sprawdza na GitHubie nowe wersje i pozwala Claude je instalować. Domyślnie nie, wtedy nie łączy się z siecią.</summary>
    public bool CheckForUpdates { get; init; }

    /// <summary>Które wersje proponować: <c>stable</c>, <c>rc</c> (także stabilne) albo <c>dev</c> (wszystkie).</summary>
    public string UpdateChannel { get; init; } = "stable";

    /// <summary>Token GitHuba do pobierania wydań z prywatnego repozytorium. Nie pokazuj go w logach ani wynikach narzędzi.</summary>
    public string? GitHubToken { get; init; }
}
