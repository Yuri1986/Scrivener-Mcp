# Format projektu Scrivener 3 dla Windows

Ustalenia z Fazy 0. Źródło: projekt testowy utworzony w Scrivenerze **3.1.6.0** (Windows 11 26H2, polski
interfejs) i 13 zrzutów kolejnych stanów, trzymanych poza tym repozytorium. Fixture `tests/fixtures/Przykład Testowy.scriv` to stan po kroku 12.

Oznaczenia:

- **[Z]** zweryfikowane na plikach testowych (w nawiasie krok, jeśli wynika z porównania „przed/po”),
- **[W]** wniosek z plików, ale nie sprawdzony wprost,
- **[?]** nieznane; nie wolno na tym polegać w kodzie.

## 1. Układ katalogów

```
Przykład Testowy.scriv/
  Przykład Testowy.scrivx          binder, metadane, definicje (XML)
  Files/
    version.txt                    "23", bez końca linii
    binder.autosave                zip: kopia bieżącego .scrivx
    binder.backup                  zip: kopia .scrivx z chwili otwarcia projektu
    search.indexes                 XML: tekst wszystkich dokumentów
    styles.xml                     definicje stylów
    writing.history                XML: słowa i znaki dziennie
    user.lock                      tylko przy otwartym projekcie
    Data/
      docs.checksum                SHA-1 plików tekstowych z Data
      <UUID>/
        content.rtf                treść
        content.<ext>              treść pliku nietekstowego (np. content.png)
        content.comments           komentarze i przypisy
        notes.rtf                  notatki
        synopsis.txt               synopsa
  Settings/                        stan interfejsu (ui.ini, ui-common.xml, recents.txt, projectpreferences.xml)
  Snapshots/<UUID>.snapshots/      snapshoty dokumentu
```

- **[Z]** Plik istnieje tylko wtedy, gdy jest treść. Pusty dokument i folder bez tekstu mają **pusty katalog** `Data/<UUID>/`.
- **[Z]** Foldery główne (Draft, Research, Trash) nie mają katalogu w `Data`. Brak katalogu nie jest więc sam w sobie uszkodzeniem.
- **[Z]** Git nie przechowuje pustych katalogów. W klonie fixture brakuje katalogów 4 pustych elementów.
  Testy muszą je odtworzyć albo nie zakładać ich istnienia.
- **[Z]** Nazwa pliku `.scrivx` jest taka jak nazwa folderu projektu. Tytuły dokumentów nie występują w nazwach plików.

## 2. Plik `.scrivx`

**[Z]** UTF-8 bez BOM, końce linii **LF**, wcięcia 4 spacje, na końcu nowa linia.

```xml
<ScrivenerProject Template="No" Version="2.0" Identifier="<UUID>" Creator="SCRWIN-3.1.6.0"
                  Device="<nazwa komputera>" Author="..." Modified="2026-12-22 12:10:58 +0100" ModID="<UUID>">
```

- **[Z]** Każdy zapis bindera zmienia `Modified` i losuje nowe `ModID` (kroki 03–09, 11).
- **[Z]** Daty mają format `yyyy-MM-dd HH:mm:ss +hhmm`, w czasie lokalnym z przesunięciem.
- **[Z]** `Device` zawiera nazwę komputera, a `Author` autora. To dane osobowe: nie wypisywać w logach ani wynikach.
- Sekcje w kolejności: `Binder`, `Collections`, `Keywords`, `SectionTypes`, `LabelSettings`, `StatusSettings`,
  `CustomMetaDataSettings`, `ProjectTargets`, `RecentWritingHistory`, `PrintSettings`.

### 2.1. Elementy bindera

```xml
<BinderItem UUID="..." Type="Text" Created="..." Modified="...">
    <Title>Pytanie? Tak: nie/może &quot;na pewno&quot;</Title>
    <MetaData>...</MetaData>
    <TextSettings><TextSelection>39,0</TextSelection></TextSettings>
    <Keywords><KeywordID>1</KeywordID></Keywords>
    <Bookmarks>...</Bookmarks>
    <Children>...</Children>
</BinderItem>
```

| `Type` | Znaczenie |
| --- | --- |
| `DraftFolder` | manuskrypt; w fixture tytuł „Szkic” |
| `ResearchFolder` | materiały; tytuł „Badania” |
| `TrashFolder` | kosz; tytuł „Kosz” |
| `Folder` | folder |
| `Text` | dokument tekstowy; może mieć `Children` (Scena 3) |
| `Image` | obraz; `MetaData/FileExtension` podaje rozszerzenie |

- **[Z]** Tytuły folderów głównych zależą od języka i użytkownika. **Draft rozpoznajemy wyłącznie po `Type="DraftFolder"`.**
- **[Z]** Kolejność w XML to kolejność w binderze.
- **[Z]** Przeniesienie do kosza to zwykłe przeniesienie elementu do `TrashFolder/Children`.
- **[Z]** `BinderItem/@Modified` zmienia się przy zmianie synopsy, notatek, keywordu, etykiety, statusu i własnych metadanych.
- **[?]** Inne wartości `Type` (PDF, strona WWW, dźwięk) nie wystąpiły. Parser musi przyjmować nieznane typy.

### 2.2. Metadane elementu

- **[Z] Include in Compile:** `<IncludeInCompile>Yes</IncludeInCompile>`. Odznaczenie **usuwa element** (Scena 3a ma
  `<MetaData/>`); wartość `No` nie wystąpiła. **Brak elementu znaczy „nie”.**
- **[Z] Label i Status:** `LabelID`, `StatusID` wskazują definicje. Brak elementu znaczy wartość domyślną (`-1`).
- **[Z] Keywords:** `<Keywords>` jest dzieckiem `BinderItem`, a nie `MetaData`. Brak keywordów: brak elementu (krok 04).
- **[Z]** Definicja pola tekstowego dodana przez serwer (`WikiPath`): `MetaDataField Type="Text" ID="wikipath" Wraps="No" Align="Left"`,
  z ID utworzonym jak w polach ze Scrivenera (tytuł małymi literami, bez spacji). Scrivener pokazuje pole i zachowuje je po własnym zapisie
  (2026-12-23).
- **[Z] Własne metadane:** `MetaData/CustomMetaData/MetaDataItem` z `FieldID` i `Value`, w pliku posortowane po `FieldID`
  (krok 09 wstawił nowe pola alfabetycznie). Puste pola nie są zapisywane.

| Typ pola | Zapis wartości |
| --- | --- |
| `Text` | tekst |
| `Checkbox` | `Yes`; niezaznaczone nieużywane pole: brak elementu |
| `List` | **ID opcji**, np. `3`, a nie jej tekst |
| `Date` | `2021-12-03 00:00:00 +0100` |

### 2.3. Definicje

```xml
<Keyword ID="4"><Title>nowy ślad</Title><Color>0.639216 0.890196 0.949020</Color></Keyword>
<Label ID="6" Color="1.000000 0.760784 0.780392">POV: Ala</Label>
<Status ID="6">Do poprawki ż</Status>
<MetaDataField Type="Text" ID="miejsce" Wraps="No" Align="Left"><Title>Miejsce</Title></MetaDataField>
<MetaDataField Type="List" ID="poradnia"><Title>Pora dnia</Title>
  <ListOptions None="Żaden"><Option ID="1">świt</Option>...</ListOptions></MetaDataField>
```

- **[Z]** Kolory to trzy liczby 0–1. `-1` oznacza brak etykiety lub statusu.
- **[Z]** Nowy keyword dostał `ID` = maksimum + 1 i trafił **na początek** listy (krok 05).
- **[Z]** ID pola to tytuł małymi literami bez spacji („Pora dnia” → `poradnia`), więc `WikiPath` → `wikipath`.
- **[?]** Jak powstaje ID pola z polskich znaków i przy kolizji. Nie dotyczy `WikiPath`.
- **[?]** Zagnieżdżone keywordy nie wystąpiły.
- **[Z]** Nazwy domyślnych statusów są zlokalizowane i mogą mieć spacje na końcu („Skorygowany szkic ”). Porównywać po obcięciu.

## 3. Pliki dokumentu

### 3.1. `synopsis.txt`

**[Z]** UTF-8 bez BOM, wiersze rozdziela LF, bez nowej linii na końcu (`tests/fixtures/style/synopsis.txt`).

### 3.2. RTF (`content.rtf`, `notes.rtf`, snapshoty)

```
{\rtf1\ansi\ansicpg1252\uc1\deff0
{\fonttbl{\f0\fmodern\fcharset238\fprq2 SitkaText;}}
{\colortbl;\red0\green0\blue0;\red255\green255\blue255;\red128\green128\blue128;}
\paperw12240\paperh15840\margl1800\margr1800\margt1440\margb1440\f0\fs24\cf0
\pard\plain \ltrch\loch {\f0\fs24\b0 Tre\loch\af0\hich\af0\dbch\af0\uc1\u347\'9C\u263\'E6 nowego dokumentu}{ }}
```

- **[Z]** Plik jest czystym ASCII, końce linii LF, brak nowej linii na końcu.
- **[Z] Pułapka kodowania:** nagłówek podaje `\ansicpg1252`, ale zapas `\'xx` jest w **stronie 1250** (font ma `\fcharset238`):
  `\u347\'9C` to „ś”. Znak trzeba brać z `\uN` i pominąć `\uc` znaków zapasowych. Samo `\'xx` dekodować według
  `\fcharset` bieżącego fontu, a dopiero potem według `\ansicpg`.
- **[Z]** Znaki spoza BMP to dwa kolejne `\uN` bez znaku minus: 🙂 = `\u55357\'3F\u56898\'3F`. Parser powinien
  przyjmować także wartości ujemne (tak dopuszcza specyfikacja RTF).
- **[Z]** Zapasem bywa najbliższa litera (`\u209\'4E`: „Ñ” → „N”) albo `?` (`\'3F`).
- **[Z]** Pauza jest zapisana jako `\emdash`, a cudzysłowy „” i wielokropek jako `\uN`.
- **[Z]** Akapity rozdziela `\par`. Po nim następuje `\plain` albo `\pard\plain`. Tabulator: `\tab`.
- **[Z]** Pogrubienie `\b1`, kursywa `\i1`, podkreślenie `\ul\ulc0`, wyłączanie `\b0`, `\i0`. Formatowanie jest per grupa `{...}`.
- **[Z]** Scrivener często dopisuje na końcu akapitu osobną grupę ze spacją `{ }`. Przy odczycie obcinać spacje na końcu akapitów.
- **[Z]** Zapis nie jest stabilny bajtowo: dopisanie akapitu w notatkach (krok 07) zmieniło też kody w niezmienionym akapicie.
  Porównywać treść, nie bajty.
- **[Z] Style** (`tests/fixtures/style/`): znaczniki w tekście. `<$Scr_Ps::0>…<!$Scr_Ps::0>` to styl akapitu, a liczba jest indeksem
  w pliku `content.styles`: UUID-y stylów z `Files/styles.xml` rozdzielone przecinkami. Nagłówek ma dodatkowo `<$Scr_H::1>` z poziomem.
  Cytat blokowy to zwykły akapit ze stylem „Block Quote”. Nazwy stylów w `styles.xml` są angielskie także przy polskim interfejsie.
- **[Z]** `content.styles` istnieje tylko, gdy dokument używa stylów, i **nie ma wpisu** w `docs.checksum`.
- **[Z] Listy:** definicje w `{\*\listtable}` i `{\*\listoverridetable}` w nagłówku. Pierwszy element ma `\lsN\ilvl0`, następne `\par\plain \ilvl0`
  bez `\pard`. Znak punktora lub numer jest w grupie `{\listtext …}` i nie należy do treści.
- **[Z]** Lista zagnieżdżona zapisywana przez serwer ma własne `\lsN` z definicją poziomów aż do swojego (`\ilvl1` i dalej) i wcięciem 720 na poziom.
  Nie jest wzorowana na pliku ze Scrivenera, ale Scrivener ją wyświetla, a Enter po ostatnim elemencie daje kolejny punktor lub numer (2026-12-23).
- **[Z]** Styl obejmujący kilka akapitów ma jedną parę znaczników (`tests/fixtures/style/zapis/`). Początek bywa zapisany **na końcu poprzedniego
  akapitu**: `Nagłówek<!$Scr_Ps::0><$Scr_Ps::1>}\par …`. O stylu akapitu decyduje więc styl otwarty przy jego tekście, a nie położenie znacznika.
- **[Z]** Styl znakowy ma znaczniki `<$Scr_Cs::N>…<!$Scr_Cs::N>`, z numerem z tej samej listy `content.styles`. „Code Span” i „Code Block” używają
  czcionki Consolas z osobnym wpisem w `\fonttbl`. Podział wiersza wewnątrz akapitu to `\line`.
- **[Z] Tabele:** wiersz to `\trowd…\cellxN`, komórki `\pard\plain \intbl\itap1{…}\cell`, a na końcu grupa z powtórzoną definicją i `\row`.
  Ostatni wiersz ma `\lastrow`. Tabela nie ma wiersza nagłówka.
- **[Z] Obraz w tekście:** `{\*\shppict{\pict{\*\nisusfilename …}\picwN\pichN\picwgoalN\pichgoalN\jpegblip <hex>}}`; wymiary docelowe to piksele × 15.
- **[?] Obraz PNG:** serwer zapisuje go tak samo, z `\pngblip`. To zapis zgodny ze specyfikacją RTF, ale niesprawdzony w Scrivenerze.
- **[?]** Wyróżnienie markerem i przekreślenie nie wystąpiły.

### 3.3. Linki, komentarze, przypisy, adnotacje

| Element | Zapis w `content.rtf` |
| --- | --- |
| link wewnętrzny | `{\field{\*\fldinst HYPERLINK "scrivlnk://<UUID>"}{\fldrslt ...}}` |
| komentarz i przypis | `HYPERLINK "scrivcmt://<ID>"`, treść w `content.comments` |
| link zewnętrzny | `HYPERLINK "https://..."`; znaki spoza ASCII jako kody RTF **wewnątrz adresu** |
| adnotacja w tekście | zwykły tekst `{\Scrv_annot \color={\R=..\G=..\B=..} \text=Adnotacja ... \end_Scrv_annot}` (z ucieczkami RTF) |

- **[Z]** Link wewnętrzny używa UUID elementu bindera, więc zmiana tytułu go nie psuje.
- **[Z]** `content.comments` to XML z `<Comment ID="..." Collapsed="No" Color="...">` i osobnym RTF w CDATA. Przypis ma `Footnote="Yes"`.
- **[Z]** Znacznik adnotacji może być podzielony między grupy RTF. Trzeba go szukać w złożonym tekście akapitu, a nie w surowym RTF.
- **[W]** Element docelowy linku ma w `.scrivx` `<Bookmarks><Bookmark BinderUUID="<źródło>">tytuł</Bookmark></Bookmarks>`,
  czyli prawdopodobnie automatyczny link zwrotny. Serwer go nie dopisuje; czy Scrivener to zauważa, pokaże test ręczny.

## 4. Snapshoty

`Snapshots/<UUID dokumentu>.snapshots/`:

- **[Z]** `yyyy-MM-dd-HH-mm-ss+hhmm.rtf`: treść dokumentu z chwili snapshotu.
- **[Z]** `index.xml`: `Snapshot` z `Title`, `Date` i kopią komentarzy oraz przypisów. Plik RTF wiąże się z wpisem przez datę.
- **[Z]** `snapshot.indexes`: sam tekst do wyszukiwania.
- **[Z]** Snapshot bez tytułu ma tytuł zlokalizowany ze statusem: „Bez tytułu (Do zrobienia)”.
- **[?]** Snapshot dokumentu ze stylami: nie wiadomo, czy i gdzie zapisują się numery stylów. Serwer pokazuje w nim cytat blokowy jako zwykły akapit.
- **[Z]** Snapshot nie zmienia `.scrivx` ani `docs.checksum` (krok 10). Nie obejmuje synopsy ani notatek.

## 5. Otwarty projekt i autozapis

- **[Z]** `Files/user.lock` powstaje przy otwarciu i znika przy normalnym zamknięciu (kroki 01, 02, 11, 12).
  Plik INI, UTF-8, CRLF: `platform`, `host`, `user`, `uuid`, `project_path`, `app_path`.
- **[Z]** Po twardym zabiciu procesu (`Stop-Process -Force`, 2026-12-22) `user.lock` **zostaje**. Sam plik nie dowodzi więc, że projekt jest
  otwarty. Kolejne otwarcie projektu przebiega bez komunikatu, a normalne zamknięcie usuwa plik.
  Reguła: istnienie pliku = odmowa zapisu, także gdy Scrivener nie działa, bo projekt może być otwarty na innym komputerze,
  a normalne otwarcie i zamknięcie w Scrivenerze jest po awarii bezpieczną drogą do zdjęcia blokady. Serwer nigdy nie usuwa `user.lock`.
- **[Z]** Autozapis działa bez ręcznego zapisu: synopsa zmieniona przy otwartym projekcie trafiła do `synopsis.txt`, `.scrivx`
  i `docs.checksum` przed zamknięciem, w ciągu kilku sekund od zmiany (krok 11; interwał autozapisu 2 s). Odczyt otwartego projektu daje niemal aktualne dane.
- **[Z]** Samo otwarcie i zamknięcie **nie zmienia treści** `.scrivx` ani `Data/` (krok 02).

## 6. Pliki pomocnicze i co z nimi robić przy zapisie

| Plik | Ustalenie | Zasada dla serwera |
| --- | --- | --- |
| `Data/docs.checksum` | **[Z]** linie `<UUID>/<plik>=<sha1>`, SHA-1 bajtów pliku, sortowane, LF; bez `content.png`. Zgodne we wszystkich 13 zrzutach | przy zmianie pliku w `Data` zaktualizować wpis. **[Z]** Nieaktualny wpis nie wywołuje komunikatu, a Scrivener sam go nie poprawia |
| `search.indexes` | **[Z]** zapisywany dopiero przy zamknięciu; przy otwartym projekcie nieaktualny (krok 11). **[Z]** Tablica korkowa po otwarciu bierze stąd synopsy: po zmianie samego `synopsis.txt` karta miała stary tekst do chwili jej wskazania, a po zmianie obu plików od razu nowy | nigdy nie czytać jako źródła treści; przy zapisie zaktualizować wpis zmienionego dokumentu. Brakujący lub nieczytelny plik zostawić bez zmian |
| `binder.autosave` | **[Z]** zip z kopią identyczną z bieżącym `.scrivx` | **[Z]** różnica po zapisie serwera nie wywołuje komunikatu; nie ruszać |
| `binder.backup` | **[Z]** zip z `.scrivx` z chwili ostatniego otwarcia | nie ruszać |
| `writing.history`, `Settings/*` | statystyki i stan okien | nie ruszać |
| `styles.xml`, `version.txt` | **[Z]** bez zmian we wszystkich krokach | nie ruszać; nieznana wersja = tylko odczyt |

**Co zmienia Scrivener w każdej operacji** (poza `binder.*`, `Settings/*` i nagłówkiem `.scrivx`):

| Operacja | Zmiany |
| --- | --- |
| synopsa (03) | `synopsis.txt`, `docs.checksum`, `Modified` elementu |
| keyword istniejący (04) | `.scrivx`: `Keywords` elementu |
| keyword nowy (05) | jak wyżej i nowa definicja `Keyword` |
| nowy dokument (06) | nowy `BinderItem`, katalog `Data/<UUID>` z `content.rtf`, `docs.checksum`, historia pisania |
| notatka (07) | `notes.rtf`, `docs.checksum`, `NotesTextSelection` |
| label i status (08) | `.scrivx`: `LabelID`, `StatusID` |
| własne metadane (09) | `.scrivx`: `CustomMetaData` |
| snapshot (10) | tylko katalog `Snapshots/` |

**Układ `search.indexes` [Z]:** `Document` posortowane po `ID` (foldery główne pominięte, kosz uwzględniony), w nim kolejno `Title`, `Synopsis`, `Text`,
`CustomMetaData` (surowe wartości pól po spacji, w kolejności ID pola), `Notes`, `Comments`. Puste elementy są pomijane.

## 7. Liczby słów

Scrivener ma dwa różne liczniki i dają różne wyniki dla tego samego tekstu:

| Miejsce | Scena 1 | Reguła odtwarzająca wynik |
| --- | --- | --- |
| pasek pod edytorem, `writing.history`, `RecentWritingHistory` | **56** | ciągi liter i cyfr; „12,50” to jedno słowo, samodzielne „—”, „€” i „🙂” się nie liczą |
| okno Statystyki | **59** | podział po białych znakach |

**[Z]** Pierwsza reguła daje dla całego manuskryptu 119 słów, dokładnie tyle, ile zapisał Scrivener w `writing.history` (`dwc="119"`).
Ta suma obejmuje także Scenę 3a, wyłączoną z kompilacji. Serwer używa pierwszej reguły, bo tę liczbę autor widzi podczas pisania.
**[?]** Słowa z łącznikiem i apostrofem oraz pismo bez spacji: próbka jest za mała, żeby potwierdzić regułę.

**[?]** Wynik „Skompilowane” (124 słowa) jest większy niż suma tekstów z włączoną kompilacją (110). Różnica to prawdopodobnie
tytuły, przypis i ustawienia zakładki *Opcje*. Serwer będzie podawał sumę tekstów, a nie wynik kompilacji.

## 8. Otwarte pytania

Nie blokują etapu 2 (odczyt):

1. Czy zakładka (Bookmark) do Sceny 1 przy „Miejsce: Gród Żmijowy” powstała sama po dodaniu linku?

Do sprawdzenia przed zapisem (etapy 3–5):

2. Jak Scrivener reaguje na pliki zmienione z zewnątrz i czy nie ostrzega o różnicy z `binder.autosave`.
   Sprawdzone 2026-12-23: **[Z]** zmiany `synopsis.txt`, `notes.rtf` i `.scrivx` przyjmuje bez komunikatu. Etykieta na karcie jest od razu nowa,
   a synopsa dopiero po wskazaniu karty, dlatego serwer aktualizuje też `search.indexes`. **[Z]** To wystarcza.
3. Czy nowy element dodany z zewnątrz do `.scrivx` pojawia się w binderze i w wyszukiwaniu bez dodatkowych kroków.
   Sprawdzone 2026-12-23: **[Z]** tak, razem z folderem nadrzędnym, stylami i trafieniem w wyszukiwaniu (wpis w `search.indexes` dodał serwer).

Snapshoty i kontrola spójności (etap 6):

4. Czy Scrivener usuwa katalog snapshotów po opróżnieniu kosza. Serwer zgłasza taki katalog tylko jako uwagę.

## 9. Różnice materiałów względem instrukcji

Fixture nie zawiera: tekstu „Śmieć.” w dokumencie z kosza, zdania „Ostatnie zdanie.” w Scenie 1 (bieżąca treść jest równa drugiemu
snapshotowi) ani nazwy „Rękopis”. „Data akcji” Sceny 1 to 2021-12-03, a nie 2024-03-12. Testy muszą odpowiadać fixture, nie instrukcji.
