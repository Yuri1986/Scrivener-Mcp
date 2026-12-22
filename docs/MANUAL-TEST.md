# Test ręczny na Windows

CI sprawdza kod na Windows, ale nie ma Scrivenera ani Claude Desktop. Te kroki sprawdzają resztę.
Jeśli coś się nie zgadza, wystarczy numer kroku, wynik i ostatnie wiersze logu
z `%LOCALAPPDATA%\ScrivenerMcp\logs`. Log może zawierać ścieżki i tytuły z projektu: usuń je przed wklejeniem.

## Etap 2: tylko odczyt

Używaj projektu testowego skopiowanego z `tests/fixtures/Przykład Testowy.scriv` do `C:\Pisanie\Test\`.

1. Pobierz artefakt `ScrivenerMcp-win-x64` z ostatniego przebiegu CI na `main` i rozpakuj do `C:\Narzedzia\ScrivenerMcp\`.
2. Skopiuj `appsettings.example.json` jako `appsettings.json` i ustaw `"ProjectRoots": [ "C:\\Pisanie\\Test" ]`.
3. Dodaj serwer do konfiguracji Claude Desktop (patrz README) i uruchom Claude Desktop ponownie.
   Oczekiwane: serwer `scrivener` ma 14 narzędzi.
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
