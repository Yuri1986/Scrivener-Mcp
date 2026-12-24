# Scrivener MCP (.NET 10)

Lokalny serwer [MCP](https://modelcontextprotocol.io) (transport stdio) dla projektów Scrivener 3 na Windows.
Pomaga autorowi powieści pracować z Claude Desktop: czyta cały projekt, a zapisuje wyłącznie informacje
pomocnicze (synopsy, notatki, metadane, nowe strony poza manuskryptem). Wymienia też artykuły o świecie
z lokalną wiki w Markdown.

**Proza w manuskrypcie (folder Draft/Manuscript) nigdy nie jest modyfikowana przez serwer.**
To reguła egzekwowana w kodzie (`WritePolicy`), nie tylko w opisach narzędzi.

Serwer nie używa kluczy API i domyślnie nie wykonuje połączeń sieciowych. Jedyny wyjątek to [aktualizacja](#aktualizacja) z GitHuba.

> Status: **wszystkie etapy gotowe.** Serwer czyta projekt, snapshoty i wiki, sprawdza spójność, zapisuje synopsy, notatki i metadane oraz tworzy własne strony. Artykuły wiki wymienia z projektem w obie strony.
> Format projektu Scrivenera na Windows opisuje [docs/FORMAT.md](docs/FORMAT.md).

## Narzędzia

| Narzędzie | Co robi |
| --- | --- |
| `find_projects`, `open_project`, `server_status` | wybór projektu z `ProjectRoots`, stan serwera |
| `project_overview`, `get_binder` | struktura projektu; przegląd z liczbą słów, synopsą i pierwszym zdaniem |
| `read_document`, `read_folder` | treść jako Markdown z przypisami i komentarzami |
| `search`, `find_mentions` | dosłowny tekst; wszystkie zdania z imieniem lub nazwą, także z końcówką odmiany |
| `word_counts` | liczba słów jak pod edytorem Scrivenera |
| `get_metadata`, `list_metadata_definitions`, `query_by_metadata` | etykiety, statusy, keywordy, pola własne |
| `export_outline` | konspekt jako tabela Markdown lub CSV |
| `list_snapshots`, `read_snapshot`, `compare_snapshot` | snapshoty; różnica względem bieżącej wersji słowo po słowie, bez formatowania |
| `verify_integrity` | brakujące i nieczytelne pliki, powtórzone UUID, osierocone katalogi; niczego nie naprawia |
| `wiki_list`, `wiki_read`, `wiki_search` | artykuły z katalogu `WikiRoot` ([docs/WIKI-FORMAT.md](docs/WIKI-FORMAT.md)) |
| `set_synopsis`, `append_note` | nowa synopsa; dopisanie sekcji z datą do notatek |
| `set_label`, `set_status`, `add_keywords`, `remove_keywords`, `set_custom_metadata` | metadane; tylko nowe keywordy mogą powstać automatycznie |
| `create_page`, `update_page` | strony w Markdown w folderze „Od Claude” (`InboxFolderTitle`), zawsze poza manuskryptem |
| `import_from_wiki`, `export_to_wiki`, `unlink` | dokument z artykułu, nowy artykuł z dokumentu spoza manuskryptu, usunięcie powiązania |
| `link_status` | stan powiązań: zgodne, do pull, do push, konflikt, zerwane |
| `pull_from_wiki`, `push_to_wiki` | aktualizacja powiązanej pary; push najpierw pokazuje podgląd, a konflikt niczego nie nadpisuje |
| `undo_last_change` | cofa ostatnią zmianę zapisaną przez serwer |
| `install_update` | instaluje nowszą wersję serwera; istnieje tylko przy `CheckForUpdates=true` |

Dokument można wskazać przez UUID, tytuł albo ścieżkę w binderze. Długie wyniki są dzielone na strony (`MaxResultChars`).
Serwer czyta pliki na dysku, więc widzi stan po ostatnim autozapisie Scrivenera. Projekt może być przy tym otwarty.

## Jak działa zapis

Zapis wymaga `AllowWrites=true` i projektu zamkniętego w Scrivenerze. Dopóki istnieje `Files\user.lock`, serwer odmawia,
także po awarii Scrivenera: wtedy otwórz projekt i zamknij go normalnie.

Każda zmiana najpierw powstaje w pamięci i przechodzi przez `WritePolicy`. Potem serwer kopiuje `.scrivx` i zmieniane pliki,
zapisuje je atomowo, sprawdza wynik i dopisuje wpis do dziennika. Gdy coś się nie uda, przywraca stan sprzed zmiany.
Razem ze zmianą aktualizuje indeks `Files\search.indexes`, żeby tablica korkowa i wyszukiwanie w Scrivenerze pokazywały nowy stan.
Zapis przerwany zamknięciem serwera jest wycofywany przed następną zmianą.

Kopie i `changelog.jsonl` leżą w `BackupDirectory\<projekt>-<identyfikator>\`, domyślnie w `%LOCALAPPDATA%\ScrivenerMcp\backups`.
Zawierają treść z projektu. Serwer sam ich nie usuwa.

`undo_last_change` odmawia, gdy zmienione pliki są nowsze niż zapis serwera, żeby nie skasować późniejszej pracy autora.

Reguły zapisu obowiązują tylko wtedy, gdy Claude korzysta z narzędzi tego serwera. Jeśli dasz mu dostęp do folderu projektu,
może zmieniać pliki bezpośrednio, z pominięciem `WritePolicy`. Nie podłączaj więc folderu z projektem do rozmowy.

### Strony i Markdown

`create_page` tworzy dokument w folderze serwera i dodaje brakujący folder na najwyższym poziomie bindera. `update_page` zmienia tylko
strony utworzone w ten sposób. Odmawia, gdy autor zmienił stronę po ostatnim zapisie serwera (chyba że `overwrite=true`) i zawsze, gdy strona
ma komentarze lub przypisy.

Obsługiwane są: akapity, listy, tabele, pogrubienie, kursywa, linki `http(s)`, a także nagłówki, cytaty i kod, jeśli projekt ma ich style
(domyślnie „Heading 1”, „Heading 2”, „Block Quote”, „Code Block” i „Code Span”). Każdy niepusty wiersz to osobny akapit. Pozostała składnia, np. obrazy,
`[[linki]]` i `###`, zostaje w tekście dosłownie. Artykuły z wiki mają więcej formatowania: [docs/WIKI-FORMAT.md](docs/WIKI-FORMAT.md).

Logi: `%LOCALAPPDATA%\ScrivenerMcp\logs`.

## Instalacja (Windows)

1. Pobierz `ScrivenerMcp-<wersja>-win-x64.zip` z zakładki Releases tego repozytorium (wersje `dev` to nocne buildy z `main`)
   albo zbuduj sam: `./publish.ps1` (wymaga .NET 10 SDK).
2. Umieść `ScrivenerMcp.exe` w stałym katalogu, np. `C:\Narzedzia\ScrivenerMcp\`.
   Exe jest self-contained: nie wymaga zainstalowanego .NET, Node ani npx.
3. Obok exe skopiuj `appsettings.example.json` jako `appsettings.json` i ustaw ścieżki.

Exe nie jest podpisany. Inteligentna kontrola aplikacji (Smart App Control) w Windows 11 może go zablokować komunikatem
„Zasady kontroli aplikacji zablokowały ten plik” i nie pozwala dodać wyjątku dla jednego programu.

### Przykładowy `appsettings.json`

```jsonc
{
  "ProjectRoots": [ "C:\\Pisanie" ],
  "AllowWrites": false,
  "InboxFolderTitle": "Od Claude",
  "BackupDirectory": "C:\\PisanieKopie\\ScrivenerMcp",
  "MaxResultChars": 40000,
  "WikiRoot": "C:\\Pisanie\\Wiki",
  "WikiDialect": "markdown",
  "WikiFolderTitle": "Wiki",
  // true = Claude mówi o nowych wersjach i może je instalować za Twoją zgodą
  "CheckForUpdates": false,
  // Które wersje instalować, także komendą "ScrivenerMcp.exe update":
  //   "stable" = tylko stabilne (np. 1.2.0)
  //   "rc"     = kandydaci do wydania i stabilne (np. 1.2.0-rc.1)
  //   "dev"    = wszystkie, także nocne buildy (np. 1.2.1-dev.3)
  "UpdateChannel": "stable"
}
```

Każde ustawienie można nadpisać zmienną środowiskową z prefiksem `SCRIVENERMCP_`,
np. `SCRIVENERMCP_AllowWrites=true`, `SCRIVENERMCP_ProjectRoots__0=C:\Pisanie`.

`BackupDirectory` powinien leżeć poza projektem i poza folderem synchronizowanym (OneDrive, Dropbox).

### Konfiguracja Claude Desktop

Plik konfiguracyjny:

| Wariant Claude Desktop | Ścieżka |
| --- | --- |
| MSIX (Microsoft Store / nowy instalator) | `%LOCALAPPDATA%\Packages\Claude_<id>\LocalCache\Roaming\Claude\claude_desktop_config.json` |
| Instalator klasyczny | `%APPDATA%\Claude\claude_desktop_config.json` |

`<id>` to sufiks pakietu MSIX; znajdziesz go poleceniem
`Get-ChildItem $env:LOCALAPPDATA\Packages -Filter 'Claude_*'`.

```json
{
  "mcpServers": {
    "scrivener": {
      "command": "C:\\Narzedzia\\ScrivenerMcp\\ScrivenerMcp.exe",
      "args": []
    }
  }
}
```

`publish.ps1` wypisuje gotowy fragment z właściwą ścieżką do exe.
Po zmianie konfiguracji zamknij Claude Desktop całkowicie (także z zasobnika) i uruchom ponownie.

## Aktualizacja

### Z terminala (zawsze dostępna)

```powershell
cd C:\Narzedzia\ScrivenerMcp
.\ScrivenerMcp.exe update                  # najnowsza według UpdateChannel; --check tylko sprawdza
.\ScrivenerMcp.exe update --channel rc     # jednorazowo inny kanał niż w ustawieniach
.\ScrivenerMcp.exe update 1.2.0-rc.1       # podana wersja, także starsza
.\ScrivenerMcp.exe rollback                # powrót do poprzedniej wersji
```

Nowa wersja działa po całkowitym zamknięciu Claude Desktop (także z zasobnika) i ponownym uruchomieniu. Zmienia się tylko
`ScrivenerMcp.exe`, a poprzedni zostaje obok jako `ScrivenerMcp.previous.exe`. Gdy nowy w ogóle się nie uruchamia, użyj
`.\ScrivenerMcp.previous.exe rollback`.

### Przez Claude (do włączenia)

Z `"CheckForUpdates": true` serwer sprawdza GitHuba przy starcie i co 12 godzin. O nowej wersji mówi Claude w wyniku najbliższego narzędzia
i w `server_status`, a po Twojej zgodzie wywołuje `install_update` z numerem wersji. `UpdateChannel` (`stable`, `rc`, `dev`) określa, które wersje
wolno mu proponować i instalować. Tego samego ustawienia używa `update` w terminalu. Brak sieci nie wpływa na resztę serwera.

Serwer nie odróżnia Twojej zgody od decyzji Claude. Zgodą jest okno Claude Desktop z pytaniem o użycie `install_update`,
więc nie ustawiaj dla tego narzędzia „zawsze zezwalaj”.

### Co jest sprawdzane

Exe pochodzi wyłącznie z Releases tego repozytorium. Serwer porównuje go z `SHA256SUMS.txt` i uruchamia na próbę, zanim cokolwiek podmieni.
Wykrywa to uszkodzone pobranie i blokadę Windows, ale nie podmienione wydanie: suma leży obok pliku, a exe nie jest podpisany.

Dopóki repozytorium jest prywatne, potrzebny jest token GitHuba (fine-grained, tylko to repozytorium, `Contents: Read-only`)
jako `"GitHubToken"` w `appsettings.json` albo zmienna `SCRIVENERMCP_GitHubToken`. W pliku leży otwartym tekstem, więc nadaj mu krótką ważność.
Po upublicznieniu repozytorium usuń go.

## Rozwój

| Gdzie | Co |
| --- | --- |
| Sesja Claude Code w chmurze (kontener Linux) | kod, testy niezależne od systemu, dokumentacja, commity i PR-y, śledzenie CI |
| GitHub Actions `windows-latest` | pełny zestaw testów, w tym `WindowsOnly`; **jedyne miarodajne źródło informacji, czy wszystko działa** |
| Komputer autora (Windows) | test ręczny ([docs/MANUAL-TEST.md](docs/MANUAL-TEST.md)), konfiguracja Claude Desktop |

Wydania, wersje i workflowy Nightly, Health i Release opisuje [docs/RELEASING.md](docs/RELEASING.md).

```bash
dotnet build
dotnet test                                        # w Linux testy WindowsOnly są pomijane z powodem
dotnet test --filter-not-trait "Category=WindowsOnly"
dotnet test --filter-trait "Category=WindowsOnly"   # tylko testy Windows
```

Testy używają xUnit v3 na Microsoft Testing Platform (`global.json` → `test.runner`).
Test wymagający Windows oznacz `[WindowsOnlyFact]` / `[WindowsOnlyTheory]`
(`tests/Scrivener.Tests/Infrastructure`): poza Windows jest raportowany jako pominięty, a trait
`Category=WindowsOnly` pozwala go filtrować.

Projekty celują w `net10.0`. `RuntimeIdentifier` (`win-x64`) jest ustawiany tylko przy publikacji.
Kod zależny od Windows trafia za interfejs, z implementacją oznaczoną `[SupportedOSPlatform("windows")]`;
analizator platform (CA1416) działa, a ostrzeżenia są błędami.

### Rozwój w chmurze

`scripts/cloud-setup.sh` instaluje .NET 10 SDK, jeśli go nie ma, i wykonuje `dotnet restore`.
Najpierw próbuje oficjalnego `dotnet-install.sh` (kanał 10.0), a gdy ta domena jest niedostępna,
pakietu `dotnet-sdk-10.0` z archiwum Ubuntu (apt).

Wymagany dostęp sieciowy (ustalony przy pierwszym uruchomieniu skryptu, 2026-12-21):

| Domena | Po co | Uwagi |
| --- | --- | --- |
| `api.nuget.org` | `dotnet restore` | wymagana zawsze |
| `builds.dotnet.microsoft.com` | `dotnet-install.sh` i pobranie SDK | domyślny poziom dostępu jej **nie** obejmuje |
| `archive.ubuntu.com`, `security.ubuntu.com` (`*.ubuntu.com`) | apt: `dotnet-sdk-10.0` (droga zapasowa) | objęte domyślnym poziomem dostępu |

Przy domyślnym poziomie dostępu skrypt instaluje SDK z apt; to wystarcza do budowania i testów.
Żeby używać oficjalnego instalatora (najnowsze wydanie SDK), dodaj `builds.dotnet.microsoft.com`
do własnej listy domen środowiska.
Telemetria .NET jest wyłączona (`DOTNET_CLI_TELEMETRY_OPTOUT`, `TESTINGPLATFORM_TELEMETRY_OPTOUT`).

W kontenerze **nie da się** sprawdzić: zachowania Scrivenera, formatu projektu tworzonego na Windows,
blokad plików i zapisu atomowego na NTFS, wykrywania procesu `Scrivener.exe`, długich ścieżek Win32,
ścieżki MSIX Claude Desktop ani działania exe. Zmiana w tych obszarach nie jest zweryfikowana,
dopóki nie przejdzie CI na Windows i, tam gdzie dotyczy, testu ręcznego autora.

## Licencja i znaki towarowe

Licencja MIT, patrz [LICENSE](LICENSE).

Projekt nie jest powiązany z Literature & Latte Ltd. ani przez nią wspierany.
Scrivener jest zarejestrowanym znakiem towarowym Literature & Latte Ltd.
