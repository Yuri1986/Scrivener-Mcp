# CLAUDE.md — konwencje projektu

Serwer MCP (stdio, .NET 10) dla projektów Scrivener 3 na Windows. Specyfikacja i kolejność etapów
są w opisie zadania; status bieżącego etapu w README.

## Reguły nienaruszalne

1. **Draft/Manuscript jest nietykalny.** Serwer nigdy nie zmienia treści dokumentów w folderze Draft
   (rozpoznawanym po typie elementu bindera, nie po tytule). Egzekwuje to `WritePolicy` w kodzie;
   każda operacja zapisująca przechodzi przez `WritePolicy`. Testy pokrywają każdą ścieżkę odmowy.
2. **Wiki jest źródłem prawdy** dla artykułów o świecie. `pull_from_wiki` jest rutyną; `push_to_wiki`
   do istniejącego artykułu wymaga `confirm=true` i najpierw pokazuje diff. Konflikt niczego nie nadpisuje.
3. **W repozytorium tylko treść syntetyczna.** Nigdy nie dodawaj plików z prawdziwego projektu autora,
   jego wiki, backupów, logów, dziennika zmian ani plików stanu — także „tymczasowo” do debugowania.
   Żadnych ścieżek z nazwą użytkownika ani prawdziwych nazw projektów w kodzie, testach, dokumentacji
   i przykładach. Używaj `C:\Pisanie\Przyklad.scriv` i podobnych. Repo ma być gotowe do upublicznienia
   bez przeglądania historii.
4. **stdout należy do protokołu MCP.** Logi wyłącznie na stderr i do pliku
   (`%LOCALAPPDATA%\ScrivenerMcp\logs`). Żadnego `Console.WriteLine` w kodzie serwera.
   Wyjątek: `UpdateCommand`, czyli komendy terminalowe, które kończą się przed startem MCP.
5. **Zapis tylko przy zamkniętym projekcie i `AllowWrites=true`**, z backupem przed zmianą, walidacją
   po zmianie, wpisem w dzienniku i automatycznym przywróceniem przy błędzie walidacji.
6. **Bez sieci i kluczy API.** Analizę tekstu robi Claude po stronie klienta. Jedyny wyjątek to aktualizacja z Releases tego repozytorium
   (`src/Scrivener.Mcp/Updates`): w serwerze domyślnie wyłączona (`CheckForUpdates`), zawsze dostępna jako `ScrivenerMcp.exe update`.
   Adres repozytorium jest stałą w kodzie, a `GitHubToken` nigdy nie trafia do logów, komunikatów ani wyników narzędzi.

## Format Scrivenera

Nie zakładaj formatu z pamięci ani z kodu innych serwerów (zaphodsdad/scrivener-mcp,
writerslogic/scrivener-mcp to tylko inspiracje funkcjonalne; nie kopiuj kodu).
Jedynym źródłem jest `docs/FORMAT.md`, oparte na projekcie testowym
utworzonym w Scrivenerze dla Windows (`tests/fixtures/`). Ustalenie bez potwierdzenia na pliku testowym oznaczaj jako
niezweryfikowane.

## Podział pracy i weryfikacja

| Gdzie | Co |
| --- | --- |
| Chmura (kontener Linux) | kod, testy niezależne od systemu, dokumentacja, PR-y |
| CI `windows-latest` | pełne testy, w tym `WindowsOnly`; jedyne miarodajne źródło |
| Komputer autora | test ręczny, Claude Desktop |

- Zmiana zależna od Windows lub Scrivenera **nie jest zweryfikowana**, dopóki nie przejdzie CI
  na Windows, a tam gdzie dotyczy — testu ręcznego autora. Mów wprost, co wymaga sprawdzenia lokalnego.
- `dotnet test` w kontenerze nie może zgłaszać fałszywych błędów: testy wymagające Windows oznaczaj
  `[WindowsOnlyFact]` / `[WindowsOnlyTheory]`.
- Po każdym etapie: krótkie podsumowanie (co działa, co przeszło CI, co wymaga testu lokalnego
  z listą kroków, otwarte pytania).

## Konwencje kodu

- `net10.0` (nie `net10.0-windows`). `RuntimeIdentifier` tylko przy publikacji (`publish.ps1`, CI).
- Wersje pakietów centralnie w `Directory.Packages.props`. Ostrzeżenia są błędami.
- Kod tylko dla Windows za interfejsem; implementacja z `[SupportedOSPlatform("windows")]`.
- Warstwy: `Scrivener.Core` (model, parser, polityka zapisu; bez MCP), `Scrivener.Wiki`
  (`IWikiStore`, `IWikiDialect`), `Scrivener.Mcp` (narzędzia MCP, hosting), `Scrivener.Tests`.
- Odczyt plików przez `SharedFile` (`FileShare.ReadWrite | FileShare.Delete`).
- Każde narzędzie MCP ma poprawne adnotacje `ReadOnly` / `Destructive` / `Idempotent` / `OpenWorld=false` (`install_update`: `OpenWorld=true`).
- Wyniki narzędzi serializowane bez escapowania polskich znaków.
- Ścieżki: bez obcinania, z obsługą >260 znaków, Unicode i spacji; testy z polskimi znakami.
- Pliki `.ps1` zapisuj w UTF-8 z BOM (Windows PowerShell 5.1).
- Materiały w `tests/fixtures/` są binarne dla gita (`.gitattributes`): bez konwersji końców linii.

## Polecenia

```bash
scripts/cloud-setup.sh          # SDK + restore w kontenerze
dotnet build
dotnet test
dotnet test --filter-not-trait "Category=WindowsOnly"
```
