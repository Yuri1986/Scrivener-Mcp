# Test ręczny na Windows

CI sprawdza kod na Windows, ale nie ma Scrivenera ani Claude Desktop. Te kroki sprawdzają resztę.
Jeśli coś się nie zgadza, wystarczy numer kroku, wynik i ostatnie wiersze logu
z `%LOCALAPPDATA%\ScrivenerMcp\logs`. Log może zawierać ścieżki i tytuły z projektu: usuń je przed wklejeniem.

## Etap 2: tylko odczyt

Używaj projektu testowego skopiowanego z `tests/fixtures/Przykład Testowy.scriv` do `C:\Pisanie\Test\`.

1. Pobierz najnowsze wydanie (`ScrivenerMcp-<wersja>-win-x64.zip`) albo artefakt `ScrivenerMcp-win-x64` z ostatniego przebiegu CI na `main` i rozpakuj do `C:\Narzedzia\ScrivenerMcp\`.
2. Skopiuj `appsettings.example.json` jako `appsettings.json` i ustaw `"ProjectRoots": [ "C:\\Pisanie\\Test" ]`.
3. Dodaj serwer do konfiguracji Claude Desktop (patrz README) i uruchom Claude Desktop ponownie.
   Oczekiwane: serwer `scrivener` ma 37 narzędzi, w tym 15 zapisujących.
4. Scrivener zamknięty. Zapytaj: „Jaki jest stan serwera Scrivenera i jakie widzisz projekty?”.
   Oczekiwane: jeden projekt, stan „zamknięty”, brak ostrzeżeń.
5. „Pokaż przegląd projektu i liczbę słów w szkicu”. Oczekiwane: razem 119 słów, 107 bez Sceny 3a.
6. „Przeczytaj Scenę 1”. Oczekiwane: poprawne polskie znaki, kursywa, pogrubienie, przypis na końcu.
7. „Znajdź wszystkie wzmianki o Borysie”. Oczekiwane: zdania ze sceny, synopsy i notatek.
8. Otwórz projekt w Scrivenerze i ponów krok 4. Oczekiwane: stan „otwarty w Scrivenerze”.
9. Nie zamykając projektu, dopisz w Scenie 4 jedno zdanie, odczekaj 5 sekund i poproś o przeczytanie Sceny 4.
   Oczekiwane: nowe zdanie jest widoczne, a Scrivener nie zgłasza błędu zapisu.
10. Poproś o otwarcie projektu spoza `ProjectRoots`. Oczekiwane: odmowa.

Dopiero potem dodaj do `ProjectRoots` katalog z prawdziwym projektem i sprawdź:

11. Czy `project_overview` pokazuje całą strukturę i czy trwa to akceptowalnie długo.
12. Czy tekst kilku scen wygląda poprawnie, zwłaszcza listy, nagłówki, cytaty i tabele. Projekt testowy ich nie zawiera.

## Etap 4: zapis synops i metadanych

Tylko na kopii projektu testowego. Ustaw `"AllowWrites": true` i uruchom Claude Desktop ponownie. Scrivener zamknięty.

1. Poproś o kolejne zmiany w Scenie 2: dwuwierszowa synopsa z polskimi znakami, notatka „sprawdzić mapę” z nagłówkiem „Do zrobienia”,
   etykieta „POV: Borys”, status „Gotowe”, nowy keyword „test ż”, pole „Pora dnia” = „zmierzch”.
2. Dopisz też notatkę do Sceny 3a, która dotąd notatek nie miała.
3. Otwórz projekt w Scrivenerze. Oczekiwane: żadnego komunikatu o odzyskiwaniu ani uszkodzeniu.
4. Sprawdź w Scenie 2 synopsę (także na tablicy korkowej), notatki, etykietę, status, keyword i pole własne. Dawne notatki mają
   zachować formatowanie. Sprawdź notatkę w Scenie 3a.
5. Sprawdź, że treść scen i kolejność w binderze się nie zmieniły.
6. Przy otwartym projekcie poproś o zmianę synopsy. Oczekiwane: odmowa.
7. Dopisz coś w Scenie 2, zamknij Scrivenera normalnie i otwórz go ponownie. Zmiany z kroku 1 mają zostać.
8. Zamknij Scrivenera, poproś o nową synopsę Sceny 4 i o cofnięcie ostatniej zmiany. Otwórz projekt. Oczekiwane: poprzednia synopsa.

## Etap 5: strony

Tylko na kopii projektu testowego, z `"AllowWrites": true` i zamkniętym Scrivenerem.

1. Poproś: „Utwórz w Scrivenerze stronę »Postać: Żaneta« w podfolderze »Postacie«: nagłówek 1 i 2, akapit z pogrubieniem, kursywą i linkiem,
   lista punktowana z zagnieżdżoną, lista numerowana, cytat”.
2. Otwórz projekt. Oczekiwane: brak komunikatów, folder „Od Claude” przed koszem, w nim „Postacie” i strona.
3. Sprawdź formatowanie: czcionka jak w reszcie projektu, style „Heading 1”, „Heading 2” i „Block Quote” rozpoznane na liście stylów,
   polskie znaki poprawne.
4. W obu listach dodaj element klawiszem Enter. Oczekiwane: kolejny punktor i kolejny numer. Sprawdź wcięcie listy zagnieżdżonej.
5. Wyszukaj w projekcie słowo, które jest tylko na nowej stronie.
   Potem zamknij Scrivenera, poproś o nową synopsę Sceny 1 i otwórz Rozdział 1 na tablicy korkowej.
   Oczekiwane: karta pokazuje nową synopsę od razu, bez klikania.
6. Dopisz na stronie zdanie, zamknij Scrivenera i poproś o zastąpienie treści strony. Oczekiwane: odmowa z informacją o zmianach autora.
7. Zgódź się na nadpisanie. Otwórz projekt i sprawdź nową treść, a potem próbną kompilację manuskryptu: strona nie może się w niej pojawić.
8. Zamknij Scrivenera, poproś o utworzenie drugiej strony i o cofnięcie ostatniej zmiany. Otwórz projekt. Oczekiwane: drugiej strony nie ma.

## Etap 6: snapshoty i kontrola spójności

Tylko odczyt, więc `AllowWrites` nie ma znaczenia. Kroki 1–4 na kopii projektu testowego.

1. W Scrivenerze zrób snapshot Sceny 2 z tytułem „Przed zmianą”. Potem zmień w niej jedno słowo, dopisz akapit i usuń jedno zdanie.
2. Odczekaj 5 sekund i poproś: „Pokaż snapshoty Sceny 2 i porównaj »Przed zmianą« z bieżącą wersją”.
   Oczekiwane: dokładnie trzy zmiany z kroku 1 i nic więcej.
3. Porównaj wynik z porównaniem w panelu snapshotów w Scrivenerze (*Compare*).
4. Zamknij Scrivenera i poproś o sprawdzenie spójności projektu. Oczekiwane: 0 błędów. Uwagi o sumach kontrolnych lub brakujących
   katalogach przyślij, jeśli projekt zmieniał tylko Scrivener i serwer.
5. Poproś o sprawdzenie spójności prawdziwego projektu. Serwer niczego w nim nie zmieni. Oczekiwane: 0 błędów i akceptowalny czas.
   Wynik zawiera tytuły i UUID, więc usuń je przed wklejeniem do zgłoszenia.

## Etap 7, część 1: odczyt wiki

1. Skopiuj `tests/fixtures/wiki/wikilinks` do `C:\Pisanie\TestWiki`. W `appsettings.json` ustaw `"WikiRoot": "C:\\Pisanie\\TestWiki"`
   i `"WikiDialect": "wikilinks"`. Uruchom Claude Desktop ponownie.
2. „Jakie artykuły są w wiki?”. Oczekiwane: 4 artykuły, przy „Postacie/Ala.md” trzy tagi.
3. „Przeczytaj z wiki artykuł o Ali”. Oczekiwane: treść dosłowna, a na liście linków jeden nieistniejący artykuł.
4. Wskaż w `WikiRoot` prawdziwą wiki i wybierz dialekt. Sprawdź liczbę artykułów i linki w kilku z nich. Serwer niczego tam nie zapisuje.

## Etap 7, część 2: import i eksport

Na kopii projektu testowego i kopii wiki z części 1, z `"AllowWrites": true` i zamkniętym Scrivenerem.

1. „Zaimportuj z wiki artykuł o Ali do podfolderu Postacie”. Otwórz projekt. Oczekiwane: brak komunikatów, dokument
   „Wiki/Postacie/Ala” z formatowaniem, keyword „postać”, a w metadanych własnych pole `WikiPath` = `Postacie/Ala.md`.
2. Zmień w Scrivenerze dowolne pole własne tego dokumentu, zamknij projekt i otwórz go ponownie. Oczekiwane: `WikiPath` zostaje.
3. Otwórz `Postacie/Ala.md` w programie do wiki. Oczekiwane: przybył tylko blok `scrivener:`, a program nie zgłasza błędu.
4. Zamknij Scrivenera. „Wyeksportuj do wiki dokument »Miejsce: Gród Żmijowy« jako Miejsca/Gród nowy”. Sprawdź artykuł.
5. Poproś o eksport Sceny 1. Oczekiwane: odmowa.
6. Cofnij ostatnią zmianę. Oczekiwane: artykuł z kroku 4 znika, a dokument traci `WikiPath`.

## Etap 7, część 3: synchronizacja

Po imporcie z części 2 (krok 1). Przed każdym poleceniem zapisu zamknij Scrivenera.

1. „Jaki jest stan powiązań z wiki?”. Oczekiwane: dokument zsynchronizowany, także po otwarciu i zamknięciu go w Scrivenerze bez zmian.
2. Zmień zdanie w artykule w programie do wiki i poproś o pobranie zmian. Oczekiwane: nowe zdanie widać w Scrivenerze.
3. Zmień jedno słowo w Scrivenerze i poproś o przeniesienie do wiki. Oczekiwane: najpierw podgląd z tym słowem, zapis po Twojej zgodzie.
   W pliku artykułu zmienił się tylko ten akapit i blok `scrivener:`.
4. Zmień ten sam akapit inaczej po obu stronach i poproś o pobranie z wiki. Oczekiwane: konflikt, obie strony bez zmian,
   obok artykułu plik `.conflict-…`. Wybierz jedną wersję i sprawdź wynik.
5. Zmień coś w artykule, a w nowej rozmowie zapytaj o stan serwera. Oczekiwane: Claude sam mówi, że jest zmiana do pobrania z wiki.
6. Poproś o nową synopsę powiązanego dokumentu. Oczekiwane: Claude przypomina o wiki i proponuje przeniesienie.
7. Zrób próbną kompilację manuskryptu. Oczekiwane: nie ma w niej dokumentów z folderu „Wiki”.

## Etap 7, część 4: wygląd artykułów

Na kopii projektu testowego i kopii wiki `wikilinks`, z zamkniętym Scrivenerem przy każdym zapisie.

1. „Zaimportuj artykuły o Borysie i Grodzie Żmijowym”. Oczekiwane: Claude mówi, że „Alę” można odświeżyć.
2. „Odśwież dokumenty z wiki”. Otwórz „Alę”. Oczekiwane: klikalne „Borys”, „grodu” i „Gród Żmijowy”, a `[[Nieistniejący]]` jako tekst;
   „Callout” pogrubiony w cytacie; blok kodu czcionką Consolas, bez ogrodzenia.
3. Kliknij link „grodu”. Oczekiwane: Scrivener otwiera „Gród Żmijowy”.
4. Zmień jedno słowo w akapicie z linkami i jedno w bloku kodu, zamknij projekt i poproś o podgląd zmian dla wiki.
   Oczekiwane: tylko te dwa słowa; w podglądzie linki mają składnię `[[…]]`, a kod język `dataview`.
5. Dopisz w wiki do dowolnego powiązanego artykułu tabelę i pobierz zmianę:
   `| Kto | Gdzie |`, `| --- | --- |`, `| [[Borys]] | [[Gród Żmijowy\|gród]] |`. Oczekiwane: tabela z klikalnymi linkami w komórkach.
6. Zmień w Scrivenerze jedno słowo w innym akapicie tych dokumentów i zamknij projekt. Oczekiwane: podgląd push pokazuje tylko to słowo.

## Etap 7, część 5: obrazy

Na tej samej kopii projektu i wiki, z zamkniętym Scrivenerem przy każdym zapisie.

1. Skopiuj do wiki dowolny plik PNG jako `mapa.png` i JPEG jako `portret.jpg`. Dopisz w „Ali” osobny akapit `![[mapa.png|300]]`
   i zdanie „Obok ![[portret.jpg]] stoi.”.
2. „Pobierz zmiany z wiki”. Otwórz „Alę”. Oczekiwane: oba obrazy widoczne, mapa o szerokości około 300 pikseli.
3. Zmień jedno słowo w zdaniu z portretem i zamknij projekt. „Pokaż, co zmieni się w wiki”. Oczekiwane: tylko to słowo;
   zapis `![[portret.jpg]]` bez zmian.
4. Otwórz „Alę” jeszcze raz. Oczekiwane: po zapisie przez Scrivenera oba obrazy nadal są widoczne.
5. Wstaw własny obraz w innym akapicie i zamknij projekt. „Pobierz Alę z wiki z force”. Oczekiwane: odmowa z powodu wstawionego obrazu.

## Aktualizacja serwera

Potrzebne są dwa wydania z komendą `update`; niżej `A` to starsze, a `B` nowsze. Użyj osobnego katalogu, np. `C:\Narzedzia\ScrivenerMcpTest`,
z własnym `appsettings.json`. Przy prywatnym repozytorium ustaw `GitHubToken` (README). Dla wersji `dev` ustaw `"UpdateChannel": "dev"`.

1. Rozpakuj `A` i w terminalu uruchom `.\ScrivenerMcp.exe update --check`. Oczekiwane: numer `B`, nic się nie zmienia.
2. Wskaż ten exe w konfiguracji Claude Desktop, ustaw `"CheckForUpdates": true` i uruchom Claude Desktop ponownie.
   Zapytaj o stan serwera. Oczekiwane: Claude mówi o `B` i pyta o zgodę, niczego nie instaluje.
3. Zgódź się. Oczekiwane: okno zgody na `install_update` z numerem `B`, potem informacja o restarcie.
4. Bez restartu poproś o przegląd projektu i listę artykułów wiki. Oczekiwane: serwer działa dalej.
5. Zamknij Claude Desktop całkowicie i uruchom ponownie. Oczekiwane: `server_status` pokazuje `B`, ustawienia są bez zmian.
6. Uruchom `.\ScrivenerMcp.exe rollback` i zrestartuj Claude Desktop. Oczekiwane: działa `A`, a Claude nie proponuje `B` ponownie.
7. Ustaw `"CheckForUpdates": false` i uruchom ponownie. Oczekiwane: nie ma narzędzia `install_update`, a `update --check` w terminalu działa.
