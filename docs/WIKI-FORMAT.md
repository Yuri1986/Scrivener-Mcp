# Format wiki

Wiki to katalog `WikiRoot` z plikami Markdown w UTF-8. Serwer nie zakłada żadnego konkretnego programu. Składnię, która zależy
od narzędzia, opisuje dialekt (`WikiDialect`).

Wiki jest źródłem prawdy: pull jest rutyną, a push do istniejącego artykułu wymaga potwierdzenia.

## Pliki

- Artykuł to plik `.md` w dowolnym podfolderze. Ścieżki są względem `WikiRoot`, z ukośnikami `/`; rozszerzenie można pominąć.
- Pliki i katalogi zaczynające się od kropki należą do narzędzia wiki: serwer ich nie pokazuje i nie otwiera.
- Dowiązania i złączenia (junction) nie są pokazywane. Ścieżka prowadząca poza `WikiRoot` jest odrzucana.
- Plik w innym kodowaniu niż UTF-8 jest zgłaszany jako błąd, a nie odczytywany z krzakami. BOM jest dozwolony.
- Odczyt niczego nie normalizuje: końce linii, BOM i front-matter pozostają takie jak w pliku.

## Front-matter

Opcjonalny blok YAML między wierszami `---` na samym początku pliku.

| Pole | Znaczenie |
| --- | --- |
| `title` | tytuł; bez tego pola tytułem jest nazwa pliku |
| `summary` | streszczenie, odpowiednik synopsy |
| `tags` | tagi jako lista albo tekst rozdzielony przecinkami; znak `#` na początku jest pomijany |
| `scrivener` | powiązanie z dokumentem: `project`, `uuid`, `last_sync`, `sync_hash` |

Pozostałe pola serwer ignoruje. Nieczytelny YAML nie blokuje odczytu treści, ale `wiki_list` go zgłasza.

## Dialekty

| | `markdown` (domyślny) | `wikilinks` |
| --- | --- | --- |
| Link | `[tekst](../Miejsca/Gród.md)`, także `<ścieżka ze spacją.md>` i `%20` | `[[Gród]]`, `[[Gród#Brama\|tekst]]`, a także linki Markdown |
| Cel linku | ścieżka względem artykułu; od `/` względem `WikiRoot` | nazwa z dowolnego folderu lub końcówka ścieżki; przy kilku pasujących wygrywa najkrótsza ścieżka |
| Tagi | tylko front-matter | front-matter i `#tag` w treści |

Osadzenia (`![[…]]`, `![…](…)`), kod i komentarze HTML nie są linkami ani tagami. Linki przez odwołanie (`[tekst][ref]`) nie są rozpoznawane;
zostają w treści bez zmian.

## Powiązanie z dokumentem

- W artykule: blok `scrivener:` we front-matter z polami `project`, `uuid`, `last_sync` i `sync_hash`. Serwer zmienia tylko ten blok.
  Jego usunięcie przywraca plik co do bajtu, a gdy artykuł nie miał front-matter, znika też dodany front-matter.
- W dokumencie: pole własne `WikiPath` ze ścieżką artykułu. Definicję pola tworzy pierwszy import lub eksport.
- `sync_hash` to SHA-256 artykułu bez bloku `scrivener:`, z końcami linii `\n`.
- Stan obu stron z ostatniej wymiany leży w dzienniku zmian w `BackupDirectory`.

| Dokument | Artykuł |
| --- | --- |
| tytuł | `title` |
| synopsa | `summary` |
| keywordy | `tags` z front-matter; tagi `#tag` z treści nie stają się keywordami |

## Treść

Akapity, nagłówki, listy, cytaty, tabele, kod, pogrubienie, kursywa i linki `http(s)` są zamieniane na formatowanie Scrivenera
i z powrotem. Każdy niepusty wiersz to osobny akapit.

Składnię, która w Scrivenerze byłaby nieczytelna, dokument pokazuje inaczej:

| W artykule | W dokumencie |
| --- | --- |
| `[[Gród#Brama\|grodu]]`, `[grodu](Gród.md)` | klikalny link „grodu”, jeśli artykuł jest w projekcie; w przeciwnym razie zapis dosłowny |
| `[[Miejsca/Gród]]` | klikalny link „Gród” |
| blok kodu z ogrodzeniem | akapity w stylu „Code Block”, bez ogrodzenia i nazwy języka |
| `` `kod` `` | tekst w stylu „Code Span” |
| `![[mapa.png]]`, `![opis](Obrazy/mapa.jpg)` | obraz; szerokość z zapisu `\|300`, najwyżej szerokość strony |
| tabela z wierszem kresek pod nagłówkiem | tabela Scrivenera z pogrubionym nagłówkiem; bez wyrównania kolumn |
| `> [!note] Tytuł` | cytat z pogrubionym tytułem; bez tytułu rodzaj calloutu, np. „Note” |
| nagłówek poziomu, na który projekt nie ma stylu | pogrubiony akapit |
| `- [ ]`, `- [x]` | punkt z ☐ albo ☑ |

- Push odtwarza zapis z artykułu: w niezmienionym akapicie znak w znak, a w zmienionym razem z kotwicą linku, rodzajem calloutu,
  poziomem nagłówka i językiem kodu. Nowy link do dokumentu powiązanego z wiki dostaje składnię dialektu.
- Pogrubiony w całości nowy tekst w miejscu tytułu calloutu lub nagłówka pozostaje tytułem. Bez pogrubienia staje się zwykłym akapitem.
- Artykuł zaimportowany później staje się celem linków dopiero po odświeżeniu: `link_status` pokazuje takie dokumenty jako zgodne
  z możliwością poprawy wyglądu, a `pull_from_wiki` je odświeża.
- Bez stylów „Code Block” i „Code Span” w projekcie kod zostaje dosłownie.
- W tabeli push zmienia tylko edytowane wiersze i zachowuje wyrównanie kolumn. Tabela bez `|` na początku wierszy albo z wierszem
  dłuższym od nagłówka zostaje tekstem. Kilka akapitów w jednej komórce łączy się w jeden.

### Obrazy

- Działają pliki PNG i JPEG z katalogu wiki, do 10 MB. W dialekcie `wikilinks` wystarczy nazwa pliku. Pozostałe formaty, adresy `http(s)`
  oraz brakujące i uszkodzone pliki zostają w dokumencie jako zapis dosłowny.
- Dokument dostaje kopię obrazu. Po podmianie pliku pod tą samą nazwą trzeba poprosić o `pull_from_wiki` z `force=true`.
- Push zachowuje zapis obrazu z artykułu, także po przeniesieniu do innego akapitu. Dokument nie zna nazw plików, więc po zamianie
  obrazów miejscami serwer przypisuje je według kolejności. Warto to sprawdzić w podglądzie zmian.
- Obraz wstawiony w Scrivenerze trafia do artykułu jako `![obraz]`, bo serwer nie zapisuje plików graficznych. Dopóki jest w dokumencie,
  `pull_from_wiki` odmawia zastąpienia treści, także z `force=true`.

Osadzenia notatek, komentarze, wyróżnienia (`==…==`, `~~…~~`) i HTML zostają w dokumencie dosłownie jako tekst.

Link wewnętrzny Scrivenera do dokumentu spoza wiki trafia do artykułu jako `[tekst](scrivlnk://UUID)`. Poza Scrivenerem nie działa,
ale import odtworzy go bez strat.
Przypisy i komentarze trafiają do artykułu jako przypisy Markdown `[^1]`. Import nie zamienia ich z powrotem na przypisy Scrivenera.

## Zasady zapisu

- Manuskrypt nigdy nie trafia do wiki. Odmawia tego zarówno `export_to_wiki`, jak i `WritePolicy`.
- Import i eksport zmieniają obie strony w jednym zapisie z kopią i wpisem w dzienniku. `undo_last_change` cofa obie strony.
  Folder wiki utworzony przy eksporcie zostaje wtedy pusty.
- Eksport nie nadpisuje istniejącego artykułu. Nazwy niedozwolone na Windows są odrzucane.

## Aktualizacja powiązanych par

Serwer porównuje obie strony ze stanem z ostatniej wymiany. Po stronie Scrivenera liczą się treść, synopsa, keywordy i tytuł,
a po stronie wiki cały artykuł bez bloku `scrivener:`.

| Zmieniło się | `link_status` | `pull_from_wiki` | `push_to_wiki` |
| --- | --- | --- | --- |
| nic | zsynchronizowane | nic nie robi | nic nie robi |
| wiki | do pull | aktualizuje dokument | odmowa bez `force` |
| Scrivener | do świadomego push | odmowa bez `force` | podgląd, zapis z `confirm=true` |
| obie strony | konflikt | kopia konfliktowa i różnica | podgląd, a z `confirm=true` kopia konfliktowa |

- Kopia konfliktowa `<nazwa>.conflict-<czas>.md` zawiera wersję ze Scrivenera. Po decyzji autora `pull_from_wiki` z `force=true`
  zostawia wersję z wiki, a `push_to_wiki` z `confirm=true` i `force=true` wersję ze Scrivenera. Kopię autor usuwa sam.
- Push zmienia tylko te akapity i pola, które zmieniły się w Scrivenerze. Pozostałe zachowują oryginalny zapis z odstępami.
  Zmieniony akapit dostaje zapis serwera, np. `*kursywa*` zamiast `_kursywa_`, a wiersze dalszego ciągu punktu łączą się w jeden.
- Pull zmienia treść, synopsę i keywordy. Tytułów w binderze serwer nie zmienia i tylko zgłasza różnicę.
- Pull działa wyłącznie w folderze `WikiFolderTitle`. Dokument wyeksportowany z innego miejsca trzeba tam najpierw przenieść w Scrivenerze.
- Pull odmawia, gdy dokument ma przypisy lub komentarze Scrivenera, bo zastąpienie treści by je usunęło.
- Dokument przeniesiony do manuskryptu przestaje być wymieniany w obie strony.
- Bez dziennika zmian artykuł, którego skrót zgadza się z `sync_hash`, jest stanem odniesienia. W przeciwnym razie powiązanie jest zerwane.

Nic nie synchronizuje się samo. Gdy zmiana synopsy lub keywordów albo cofnięcie zostawia obie strony różne, wynik narzędzia ma pole
`reminder`, które Claude ma przekazać autorowi. `open_project` i `server_status` podają w nim liczbę par czekających na wymianę,
także po zmianach zrobionych poza serwerem.
