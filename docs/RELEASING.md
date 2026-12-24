# Wydania i workflowy

| Workflow | Kiedy | Co robi |
| --- | --- | --- |
| CI | PR i push do `main` | pełne testy na Windows |
| Nightly | codziennie 02:20 UTC, ręcznie | build deweloperski, jeśli serwer się zmienił |
| Health | codziennie 05:30 UTC, ręcznie, PR zmieniający pakiety | podatności i licencje pakietów, linki, CodeQL |
| Release | ręcznie | kandydat (rc) albo wersja stabilna |
| Package | z Nightly i Release, PR zmieniający budowanie paczki | testy, publikacja exe, testy end-to-end na tym exe, zip |

Cron GitHuba bywa opóźniony o godziny. Nie szkodzi to tym przebiegom, bo liczy się stan `main`, a nie godzina.

## Wersje

| Rodzaj | Tag | Kto wydaje |
| --- | --- | --- |
| stabilna | `v1.0.0` | Release, rodzaj `stable` |
| kandydat | `v1.0.0-rc.1` | Release, rodzaj `rc`; numer dobiera się sam |
| deweloperska | `v1.0.1-dev.1` | Nightly |

Numer buildu deweloperskiego wynika z tagów: po stabilnej `1.0.0` jest to `1.0.1-dev.N`, a gdy istnieje wyższy kandydat, jego `X.Y.Z`.
Żeby zacząć nową wersję przed pierwszym kandydatem, uruchom Nightly ręcznie z `next_version`.

Wersję pokazuje `server_status`. Build lokalny ma `0.0.0-local`.

## Jak wydać wersję

1. Actions → Release → Run workflow na `main`: wersja `1.0.0`, rodzaj `rc`.
2. Sprawdź kandydata ręcznie ([MANUAL-TEST.md](MANUAL-TEST.md)). CI nie ma Scrivenera ani Claude Desktop.
3. Uruchom Release jeszcze raz z tą samą wersją i rodzajem `stable`.

Tag i wydanie powstają dopiero po testach. Wydanie zawiera `ScrivenerMcp-<wersja>-win-x64.zip` i `SHA256SUMS.txt`.
Wydanie stabilne usuwa wydania i tagi `rc` oraz `dev`, które zastępuje.

## Aktualizacja u użytkownika

`ScrivenerMcp.exe update` i `install_update` (README, „Aktualizacja”) polegają na tagu `v<wersja>`, oznaczeniu wydania wstępnego, nazwach
`ScrivenerMcp-<wersja>-win-x64.zip` i `SHA256SUMS.txt`, pliku `ScrivenerMcp.exe` w głównym katalogu zipa oraz argumencie `--version`.
Zmiana któregokolwiek odcina od aktualizacji wersje już zainstalowane. Wydanie bez kompletu plików jest pomijane.

## Gdy coś nie przechodzi

Przebiegi z harmonogramu otwierają zgłoszenie (issue), po jednym na kontrolę, i zamykają je po następnym udanym.
Po czerwonej nocy nie ma nowego wydania, a następna próbuje ponownie. Przebiegi ręczne zgłoszeń nie tworzą.

Exe nie jest podpisany.
