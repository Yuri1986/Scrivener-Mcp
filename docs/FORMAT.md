# Scrivener 3 project format on Windows

Findings of Phase 0. Source: a test project created in Scrivener **3.1.6.0** (Windows 11 26H2, Polish
interface) and 13 captures of successive states, kept outside this repository. The fixture `tests/fixtures/Przykład Testowy.scriv` is the state after step 12.

Markers:

- **[V]** verified on the test files (with the step in parentheses if it follows from a before/after comparison),
- **[I]** inferred from the files, but not checked directly,
- **[?]** unknown; code must not rely on it.

Titles and values quoted in Polish come from the test project.

## 1. Directory layout

```
Przykład Testowy.scriv/
  Przykład Testowy.scrivx          binder, metadata, definitions (XML)
  Files/
    version.txt                    "23", without a line ending
    binder.autosave                zip: copy of the current .scrivx
    binder.backup                  zip: copy of the .scrivx from when the project was opened
    search.indexes                 XML: text of all documents
    styles.xml                     style definitions
    writing.history                XML: words and characters per day
    user.lock                      only while the project is open
    Data/
      docs.checksum                SHA-1 of the text files in Data
      <UUID>/
        content.rtf                content
        content.<ext>              content of a non-text file (e.g. content.png)
        content.comments           comments and footnotes
        notes.rtf                  notes
        synopsis.txt               synopsis
  Settings/                        interface state (ui.ini, ui-common.xml, recents.txt, projectpreferences.xml)
  Snapshots/<UUID>.snapshots/      snapshots of a document
```

- **[V]** A file exists only when it has content. An empty document and a folder without text have an **empty directory** `Data/<UUID>/`.
- **[V]** The main folders (Draft, Research, Trash) have no directory in `Data`. So a missing directory is not in itself damage.
- **[V]** Git does not store empty directories. A clone of the fixture lacks the directories of 4 empty items.
  Tests must recreate them or not assume that they exist.
- **[V]** The `.scrivx` file has the same name as the project folder. Document titles do not appear in file names.

## 2. The `.scrivx` file

**[V]** UTF-8 without BOM, **LF** line endings, 4-space indentation, a newline at the end.

```xml
<ScrivenerProject Template="No" Version="2.0" Identifier="<UUID>" Creator="SCRWIN-3.1.6.0"
                  Device="<computer name>" Author="..." Modified="2026-12-22 12:10:58 +0100" ModID="<UUID>">
```

- **[V]** Every save of the binder changes `Modified` and draws a new `ModID` (steps 03–09, 11).
- **[V]** Dates have the format `yyyy-MM-dd HH:mm:ss +hhmm`, in local time with the offset.
- **[V]** `Device` contains the computer name, and `Author` the author. This is personal data: do not write it to logs or results.
- Sections in order: `Binder`, `Collections`, `Keywords`, `SectionTypes`, `LabelSettings`, `StatusSettings`,
  `CustomMetaDataSettings`, `ProjectTargets`, `RecentWritingHistory`, `PrintSettings`.

### 2.1. Binder items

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

| `Type` | Meaning |
| --- | --- |
| `DraftFolder` | manuscript; titled "Szkic" in the fixture |
| `ResearchFolder` | research; titled "Badania" |
| `TrashFolder` | trash; titled "Kosz" |
| `Folder` | folder |
| `Text` | text document; may have `Children` (Scena 3) |
| `Image` | image; `MetaData/FileExtension` gives the extension |

- **[V]** The titles of the main folders depend on the language and the user. **We recognise the Draft only by `Type="DraftFolder"`.**
- **[V]** The order in the XML is the order in the binder.
- **[V]** Moving to the trash is an ordinary move of the item to `TrashFolder/Children`.
- **[V]** `BinderItem/@Modified` changes when the synopsis, notes, a keyword, label, status or custom metadata change.
- **[?]** Other values of `Type` (PDF, web page, sound) did not occur. The parser must accept unknown types.

### 2.2. Item metadata

- **[V] Include in Compile:** `<IncludeInCompile>Yes</IncludeInCompile>`. Unticking it **removes the element** (Scena 3a has
  `<MetaData/>`); the value `No` did not occur. **A missing element means "no".**
- **[V] Label and Status:** `LabelID` and `StatusID` point to definitions. A missing element means the default value (`-1`).
- **[V] Keywords:** `<Keywords>` is a child of `BinderItem`, not of `MetaData`. No keywords: no element (step 04).
- **[V]** Definition of a text field added by the server (`WikiPath`): `MetaDataField Type="Text" ID="wikipath" Wraps="No" Align="Left"`,
  with an ID formed as in fields made by Scrivener (the title in lower case, without spaces). Scrivener shows the field and keeps it after its own save
  (2026-12-23).
- **[V] Custom metadata:** `MetaData/CustomMetaData/MetaDataItem` with `FieldID` and `Value`, sorted by `FieldID` in the file
  (step 09 inserted new fields alphabetically). Empty fields are not written.

| Field type | How the value is written |
| --- | --- |
| `Text` | text |
| `Checkbox` | `Yes`; an unticked, unused field: no element |
| `List` | **ID of the option**, e.g. `3`, not its text |
| `Date` | `2021-12-03 00:00:00 +0100` |

### 2.3. Definitions

```xml
<Keyword ID="4"><Title>nowy ślad</Title><Color>0.639216 0.890196 0.949020</Color></Keyword>
<Label ID="6" Color="1.000000 0.760784 0.780392">POV: Ala</Label>
<Status ID="6">Do poprawki ż</Status>
<MetaDataField Type="Text" ID="miejsce" Wraps="No" Align="Left"><Title>Miejsce</Title></MetaDataField>
<MetaDataField Type="List" ID="poradnia"><Title>Pora dnia</Title>
  <ListOptions None="Żaden"><Option ID="1">świt</Option>...</ListOptions></MetaDataField>
```

- **[V]** Colors are three numbers 0–1. `-1` means no label or no status.
- **[V]** A new keyword got `ID` = maximum + 1 and went to the **start** of the list (step 05).
- **[V]** The field ID is the title in lower case without spaces ("Pora dnia" → `poradnia`), so `WikiPath` → `wikipath`.
- **[?]** How a field ID is formed from Polish characters and in case of a collision. Does not affect `WikiPath`.
- **[?]** Nested keywords did not occur.
- **[V]** The names of the default statuses are localized and may have trailing spaces ("Skorygowany szkic "). Compare after trimming.

## 3. Document files

### 3.1. `synopsis.txt`

**[V]** UTF-8 without BOM, lines separated by LF, no newline at the end (`tests/fixtures/style/synopsis.txt`).

### 3.2. RTF (`content.rtf`, `notes.rtf`, snapshots)

```
{\rtf1\ansi\ansicpg1252\uc1\deff0
{\fonttbl{\f0\fmodern\fcharset238\fprq2 SitkaText;}}
{\colortbl;\red0\green0\blue0;\red255\green255\blue255;\red128\green128\blue128;}
\paperw12240\paperh15840\margl1800\margr1800\margt1440\margb1440\f0\fs24\cf0
\pard\plain \ltrch\loch {\f0\fs24\b0 Tre\loch\af0\hich\af0\dbch\af0\uc1\u347\'9C\u263\'E6 nowego dokumentu}{ }}
```

- **[V]** The file is pure ASCII, with LF line endings and no newline at the end.
- **[V] Encoding trap:** the header says `\ansicpg1252`, but the fallback `\'xx` is in **code page 1250** (the font has `\fcharset238`):
  `\u347\'9C` is "ś". Take the character from `\uN` and skip `\uc` fallback characters. Decode a lone `\'xx` by the
  `\fcharset` of the current font, and only then by `\ansicpg`.
- **[V]** Characters outside the BMP are two consecutive `\uN` without a minus sign: 🙂 = `\u55357\'3F\u56898\'3F`. The parser should
  accept negative values too (the RTF specification allows them).
- **[V]** The fallback is either the nearest letter (`\u209\'4E`: "Ñ" → "N") or `?` (`\'3F`).
- **[V]** An em dash is written as `\emdash`, and the quotation marks „” and the ellipsis as `\uN`.
- **[V]** Paragraphs are separated by `\par`. It is followed by `\plain` or `\pard\plain`. Tab: `\tab`.
- **[V]** Bold `\b1`, italics `\i1`, underline `\ul\ulc0`, switched off with `\b0`, `\i0`. Formatting is per group `{...}`.
- **[V]** Scrivener often adds a separate group with a space `{ }` at the end of a paragraph. Trim trailing spaces of paragraphs when reading.
- **[V]** The output is not byte-stable: adding a paragraph to the notes (step 07) also changed the codes in an unchanged paragraph.
  Compare content, not bytes.
- **[?]** The server's edits of the manuscript put a new paragraph into the group of the text next to it, as `\par ` without `\plain` or `\pard`. That is valid RTF,
  but it is not known yet whether Scrivener shows and saves it as an ordinary paragraph (`docs/MANUAL-TEST.md`, stage 8).
- **[V] Styles** (`tests/fixtures/style/`): markers in the text. `<$Scr_Ps::0>…<!$Scr_Ps::0>` is a paragraph style, and the number is an index
  into the file `content.styles`: UUIDs of the styles from `Files/styles.xml` separated by commas. A heading also has `<$Scr_H::1>` with the level.
  A block quote is an ordinary paragraph with the style "Block Quote". The style names in `styles.xml` are English even with a Polish interface.
- **[V]** `content.styles` exists only when the document uses styles, and it **has no entry** in `docs.checksum`.
- **[V] Lists:** definitions in `{\*\listtable}` and `{\*\listoverridetable}` in the header. The first item has `\lsN\ilvl0`, the next ones `\par\plain \ilvl0`
  without `\pard`. The bullet or number is in a `{\listtext …}` group and is not part of the content.
- **[V]** A nested list written by the server has its own `\lsN` that defines the levels down to its own (`\ilvl1` and deeper) and an indent of 720 per level.
  It is not modelled on a file from Scrivener, but Scrivener displays it, and Enter after the last item gives the next bullet or number (2026-12-23).
- **[V]** A style that spans several paragraphs has one pair of markers (`tests/fixtures/style/saved/`). The start may be written **at the end of the previous
  paragraph**: `Heading<!$Scr_Ps::0><$Scr_Ps::1>}\par …`. So the style of a paragraph is the one open at its text, not the one whose marker sits in it.
- **[V]** A character style has the markers `<$Scr_Cs::N>…<!$Scr_Cs::N>`, with a number from the same `content.styles` list. "Code Span" and "Code Block" use
  the Consolas font with a separate entry in `\fonttbl`. A line break inside a paragraph is `\line`.
- **[V] Tables:** a row is `\trowd…\cellxN`, cells `\pard\plain \intbl\itap1{…}\cell`, and at the end a group with the definition repeated and `\row`.
  The last row has `\lastrow`. A table has no header row.
- **[V] Image in the text:** `{\*\shppict{\pict{\*\nisusfilename …}\picwN\pichN\picwgoalN\pichgoalN\jpegblip <hex>}}`; the target dimensions are pixels × 15.
- **[V] PNG image:** the server writes it the same way, with `\pngblip`. Scrivener displays it and keeps it after its own save (2026-12-26).
- **[V] Strikethrough** is `\strike\strikec0` in the group of the text, after `\b0\i0` (2026-12-26).
- **[V] Highlight** is `\cb5\highlight5` in the same place, both with the number of the color in `\colortbl`. The yellow of the toolbar is
  `\red255\green250\blue145`. A text color is `\cfN` (2026-12-26).

### 3.3. Links, comments, footnotes, annotations

| Element | How it is written in `content.rtf` |
| --- | --- |
| internal link | `{\field{\*\fldinst HYPERLINK "scrivlnk://<UUID>"}{\fldrslt ...}}` |
| comment and footnote | `HYPERLINK "scrivcmt://<ID>"`, with the content in `content.comments` |
| external link | `HYPERLINK "https://..."`; non-ASCII characters as RTF codes **inside the address** |
| inline annotation | plain text `{\Scrv_annot \color={\R=..\G=..\B=..} \text=Adnotacja ... \end_Scrv_annot}` (with RTF escapes) |

- **[V]** An internal link uses the UUID of the binder item, so changing the title does not break it.
- **[V]** `content.comments` is XML with `<Comment ID="..." Collapsed="No" Color="...">` and separate RTF in CDATA. A footnote has `Footnote="Yes"`.
- **[V]** An annotation marker may be split between RTF groups. Look for it in the assembled text of the paragraph, not in the raw RTF.
- **[I]** The target item of a link has `<Bookmarks><Bookmark BinderUUID="<source>">title</Bookmark></Bookmarks>` in the `.scrivx`,
  which is probably an automatic back link. The server does not add it; the manual test will show whether Scrivener notices.

## 4. Snapshots

`Snapshots/<document UUID>.snapshots/`:

- **[V]** `yyyy-MM-dd-HH-mm-ss+hhmm.rtf`: content of the document at the time of the snapshot.
- **[V]** `index.xml`: `Snapshot` with `Title`, `Date` and a copy of the comments and footnotes. The RTF file is matched to its entry by date.
- **[V]** `snapshot.indexes`: just the text, for searching.
- **[V]** A snapshot without a title has a localized title with the status: "Bez tytułu (Do zrobienia)".
- **[?]** Snapshot of a document with styles: it is not known whether and where the style numbers are saved. The server shows a block quote in it as an ordinary paragraph.
- **[V]** A snapshot changes neither the `.scrivx` nor `docs.checksum` (step 10). It covers neither the synopsis nor the notes.

## 5. Open project and autosave

- **[V]** `Files/user.lock` is created on opening and disappears on a normal close (steps 01, 02, 11, 12).
  An INI file, UTF-8, CRLF: `platform`, `host`, `user`, `uuid`, `project_path`, `app_path`.
- **[V]** After the process is killed (`Stop-Process -Force`, 2026-12-22) `user.lock` **stays**. So the file alone does not prove that the project is
  open. The next opening of the project shows no message, and a normal close removes the file.
  Rule: the file exists = refuse to write, even when Scrivener is not running, because the project may be open on another computer,
  and opening and closing it normally in Scrivener is a safe way to release the lock after a crash. The server never deletes `user.lock`.
- **[V]** Autosave works without a manual save: a synopsis changed in an open project reached `synopsis.txt`, the `.scrivx`
  and `docs.checksum` before closing, within a few seconds of the change (step 11; autosave interval 2 s). Reading an open project gives nearly current data.
- **[V]** Opening and closing alone **does not change the content** of the `.scrivx` or `Data/` (step 02).

## 6. Auxiliary files and what to do with them when writing

| File | Finding | Rule for the server |
| --- | --- | --- |
| `Data/docs.checksum` | **[V]** lines `<UUID>/<file>=<sha1>`, SHA-1 of the file's bytes, sorted, LF; without `content.png`. Correct in all 13 captures | update the entry when a file in `Data` changes. **[V]** An outdated entry causes no message, and Scrivener does not correct it by itself |
| `search.indexes` | **[V]** written only on closing; outdated while the project is open (step 11). **[V]** The corkboard takes synopses from here after opening: when only `synopsis.txt` had changed, the card showed the old text until it was selected, and when both files had changed, the new text right away | never read it as a source of content; update the entry of the changed document when writing. Leave a missing or unreadable file unchanged |
| `binder.autosave` | **[V]** zip with a copy identical to the current `.scrivx` | **[V]** a difference after a write by the server causes no message; leave it alone |
| `binder.backup` | **[V]** zip with the `.scrivx` from the last opening | leave it alone |
| `writing.history`, `Settings/*` | statistics and window state | leave them alone |
| `styles.xml`, `version.txt` | **[V]** unchanged in all steps | leave them alone; unknown version = read only |

**What Scrivener changes in each operation** (apart from `binder.*`, `Settings/*` and the `.scrivx` header):

| Operation | Changes |
| --- | --- |
| synopsis (03) | `synopsis.txt`, `docs.checksum`, `Modified` of the item |
| existing keyword (04) | `.scrivx`: `Keywords` of the item |
| new keyword (05) | as above, plus a new `Keyword` definition |
| new document (06) | new `BinderItem`, directory `Data/<UUID>` with `content.rtf`, `docs.checksum`, writing history |
| note (07) | `notes.rtf`, `docs.checksum`, `NotesTextSelection` |
| label and status (08) | `.scrivx`: `LabelID`, `StatusID` |
| custom metadata (09) | `.scrivx`: `CustomMetaData` |
| snapshot (10) | only the `Snapshots/` directory |

**Layout of `search.indexes` [V]:** `Document` elements sorted by `ID` (main folders omitted, trash included), each with, in order, `Title`, `Synopsis`, `Text`,
`CustomMetaData` (raw field values separated by spaces, in the order of field IDs), `Notes`, `Comments`. Empty elements are omitted.

## 7. Word counts

Scrivener has two different counters, and they give different results for the same text:

| Place | Scena 1 | Rule that reproduces the result |
| --- | --- | --- |
| bar below the editor, `writing.history`, `RecentWritingHistory` | **56** | runs of letters and digits; "12,50" is one word, a lone "—", "€" and "🙂" do not count |
| Statistics window | **59** | splitting on white space |

**[V]** The first rule gives 119 words for the whole manuscript, exactly what Scrivener recorded in `writing.history` (`dwc="119"`).
That total also includes Scena 3a, which is excluded from compile. The server uses the first rule, because it is the number the author sees while writing.
**[?]** Words with a hyphen or an apostrophe, and scripts without spaces: the sample is too small to confirm the rule.

**[?]** The "Compiled" result (124 words) is higher than the total of the texts included in compile (110). The difference is probably
the titles, the footnote and the settings of the *Options* tab. The server reports the total of the texts, not the compile result.

## 8. Open questions

They do not block stage 2 (reading):

1. Did the bookmark to Scena 1 at "Miejsce: Gród Żmijowy" appear by itself after the link was added?

To be checked before writing (stages 3–5):

2. How Scrivener reacts to files changed from outside, and whether it warns about a difference from `binder.autosave`.
   Checked 2026-12-23: **[V]** it accepts changes of `synopsis.txt`, `notes.rtf` and the `.scrivx` without a message. The label on the card is new right away,
   but the synopsis only after the card is selected, which is why the server also updates `search.indexes`. **[V]** That is enough.
3. Whether a new item added to the `.scrivx` from outside appears in the binder and in search without further steps.
   Checked 2026-12-23: **[V]** yes, together with its parent folder, styles and a search hit (the server added the entry in `search.indexes`).

Snapshots and integrity check (stage 6):

4. Whether Scrivener removes the snapshot directory after the trash is emptied. The server reports such a directory only as a remark.

## 9. Differences between the material and the instructions

The fixture does not contain: the text "Śmieć." in the document in the trash, the sentence "Ostatnie zdanie." in Scena 1 (its current content equals the second
snapshot), or the name "Rękopis". "Data akcji" of Scena 1 is 2021-12-03, not 2024-03-12. Tests must match the fixture, not the instructions.
