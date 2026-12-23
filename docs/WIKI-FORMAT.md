# Format wiki

Wiki to katalog `WikiRoot` z plikami Markdown w UTF-8. Serwer nie zakłada żadnego konkretnego programu. Składnię, która zależy
od narzędzia, opisuje dialekt (`WikiDialect`).

Na razie serwer wiki tylko czyta. Import, eksport i synchronizacja dojdą w dalszej części etapu 7.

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
