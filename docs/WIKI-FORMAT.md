# Wiki format

The wiki is the `WikiRoot` folder with Markdown files in UTF-8. The server does not assume any particular program. Syntax that depends
on the tool is described by a dialect (`WikiDialect`).

The wiki is the source of truth: pull is routine, and push to an existing article requires confirmation.

## Files

- An article is a `.md` file in any subfolder. Paths are relative to `WikiRoot`, with `/` slashes; the extension can be omitted.
- Files and folders starting with a dot belong to the wiki tool: the server neither shows nor opens them.
- Symbolic links and junctions are not shown. A path that leads outside `WikiRoot` is rejected.
- A file in an encoding other than UTF-8 is reported as an error instead of being read as garbled text. A BOM is allowed.
- Reading normalizes nothing: line endings, the BOM and the front matter stay as they are in the file.

## Front matter

An optional YAML block between `---` lines at the very start of the file.

| Field | Meaning |
| --- | --- |
| `title` | title; without this field the title is the file name |
| `summary` | summary, the counterpart of the synopsis |
| `tags` | tags as a list or as comma-separated text; a leading `#` is dropped |
| `scrivener` | link to a document: `project`, `uuid`, `last_sync`, `sync_hash` |

The server ignores other fields. Unreadable YAML does not prevent reading the content, but `wiki_list` reports it.

## Dialects

| | `markdown` (default) | `wikilinks` |
| --- | --- | --- |
| Link | `[text](../Places/Castle.md)`, also `<path with a space.md>` and `%20` | `[[Castle]]`, `[[Castle#Gate\|text]]`, and also Markdown links |
| Link target | path relative to the article; with a leading `/` relative to `WikiRoot` | a name from any folder or the end of a path; when several match, the shortest path wins |
| Tags | front matter only | front matter and `#tag` in the content |

Embeds (`![[…]]`, `![…](…)`), code and HTML comments are neither links nor tags. Reference links (`[text][ref]`) are not recognised;
they stay in the content unchanged.

## Link to a document

- In the article: a `scrivener:` block in the front matter with the fields `project`, `uuid`, `last_sync` and `sync_hash`. The server changes only this block.
  Removing it restores the file byte for byte, and if the article had no front matter, the added front matter disappears too.
- In the document: the custom field `WikiPath` with the path of the article. The first import or export creates the field definition.
- `sync_hash` is the SHA-256 of the article without the `scrivener:` block, with `\n` line endings.
- The state of both sides at the last exchange is kept in the change journal in `BackupDirectory`. After the project is moved to another folder, the server
  recognises the state from the old folder by `sync_hash`.

| Document | Article |
| --- | --- |
| title | `title` |
| synopsis | `summary` |
| keywords | `tags` from the front matter; `#tag` tags from the content do not become keywords |

## Content

Paragraphs, headings, lists, quotes, tables, code, bold, italics and `http(s)` links are converted to Scrivener formatting
and back. Every non-empty line is a separate paragraph.

Syntax that would be hard to read in Scrivener is shown differently in the document:

| In the article | In the document |
| --- | --- |
| `[[Castle#Gate\|the keep]]`, `[the keep](Castle.md)` | a clickable link "the keep" if the article is in the project; otherwise the literal text |
| `[[Places/Castle]]` | a clickable link "Castle" |
| fenced code block | paragraphs in the "Code Block" style, without the fence and the language name |
| `` `code` `` | text in the "Code Span" style |
| `![[map.png]]`, `![caption](Images/map.jpg)` | an image; the width comes from `\|300`, up to the page width |
| table with a dash row below the header | a Scrivener table with a bold header; without column alignment |
| `> [!note] Title` | a quote with a bold title; without a title, the kind of the callout, e.g. "Note" |
| heading of a level the project has no style for | a bold paragraph |
| `- [ ]`, `- [x]` | an item with ☐ or ☑ |
| `~~text~~`, `==text==` | strikethrough, highlighted text |

- Push restores the notation of the article: character for character in an unchanged paragraph, and in a changed one together with the link anchor, the kind of callout,
  the heading level and the code language. A new link to a document that is linked to the wiki gets the syntax of the dialect.
- New text in place of a callout title or a heading stays a title if all of it is bold. Without bold it becomes an ordinary paragraph.
- An article imported later becomes a link target only after a refresh: `link_status` shows such documents as in sync
  with a look that can be refreshed, and `pull_from_wiki` refreshes them.
- Markdown has one kind of highlight. The server writes it in yellow, so a pull turns highlights of another color yellow; a push does not touch the document.
- Without the "Code Block" and "Code Span" styles in the project, code stays literal.
- In a table, push changes only the edited rows and keeps the column alignment. A table without `|` at the start of its rows, or with a row
  longer than the header, stays as text. Several paragraphs in one cell are joined into one.

### Images

- PNG and JPEG files from the wiki folder work, up to 10 MB. In the `wikilinks` dialect the file name is enough. Other formats, `http(s)` addresses
  and missing or damaged files stay in the document as literal text.
- The document gets a copy of the image. After replacing a file under the same name, ask for `pull_from_wiki` with `force=true`.
- Push keeps the article's notation of the image, also after it is moved to another paragraph. The document does not know file names, so after images
  are swapped the server assigns them in order. It is worth checking this in the preview of changes.
- An image inserted in Scrivener appears in the article as `![image]`, because the server does not write image files. While it is in the document,
  `pull_from_wiki` refuses to replace the content, even with `force=true`.

Embedded notes, comments and HTML stay in the document literally, as text.

An internal Scrivener link to a document outside the wiki appears in the article as `[text](scrivlnk://UUID)`. It does not work outside Scrivener,
but an import restores it without loss.
Footnotes and comments appear in the article as Markdown footnotes `[^1]`, starting with `Footnote:` or `Comment:`. An import does not turn them back into Scrivener footnotes.

Versions up to 1.0.0-rc.1 wrote these markers in Polish (`![obraz]`, `Przypis:`, `Komentarz:`, `[Adnotacja: …]`). The server treats both forms as equal,
so existing articles stay in sync, and push leaves the old form in unchanged paragraphs.

## Write rules

- The manuscript never goes to the wiki. Both `export_to_wiki` and `WritePolicy` refuse it.
- Import and export change both sides in one write, with a backup and a journal entry. `undo_last_change` undoes both sides.
  A wiki folder created by the export is then left empty.
- Export does not overwrite an existing article. Names not allowed on Windows are rejected.

## Updating linked pairs

The server compares both sides with their state at the last exchange. On the Scrivener side the content, synopsis, keywords and title count,
and on the wiki side the whole article without the `scrivener:` block.

| What changed | `link_status` | `pull_from_wiki` | `push_to_wiki` |
| --- | --- | --- | --- |
| nothing | in sync | does nothing | does nothing |
| the wiki | to pull | updates the document | refuses without `force` |
| Scrivener | to push deliberately | refuses without `force` | preview, writes with `confirm=true` |
| both sides | conflict | shows the difference, writes nothing | preview, writes nothing without `force` |

- `resolve_differences` settles any pair that is not in sync, one difference at a time: a changed paragraph or a block of added or removed lines, the title,
  the synopsis and the keywords. For each it shows both versions and which side changed since the last exchange; a paragraph written in another notation
  can be shown as changed on both sides. The choices are bound to the version of the list, so they never apply to newer texts.
- When every choice is for Scrivener, only the article is written, so a document outside the wiki folder or with comments works too.
  Choosing the title from the wiki leaves the binder title as it is.
- To take one whole side, `pull_from_wiki` with `force=true` keeps the version from the wiki, and `push_to_wiki` with `confirm=true` and `force=true`
  keeps the version from Scrivener.
- Versions up to 1.0.0-rc.2 saved the version from Scrivener as `<name>.conflict-<time>.md`. Such files can be deleted.
- Push changes only the paragraphs and fields that changed in Scrivener. The others keep their original notation and spacing.
  A changed paragraph gets the server's notation, e.g. `*italics*` instead of `_italics_`, and continuation lines of a list item are joined into one.
- Pull changes the content, the synopsis and the keywords. The server does not change binder titles and only reports the difference.
- Pull works only in the `WikiFolderTitle` folder. A document exported from elsewhere must first be moved there in Scrivener.
- Pull refuses when the document has Scrivener footnotes or comments, because replacing the content would remove them.
- A document moved to the manuscript is no longer exchanged in either direction.
- Without the change journal, an article whose hash matches `sync_hash` is the reference state. Otherwise the link is broken.

Nothing synchronizes by itself. When a change of the synopsis or keywords, or an undo, leaves the two sides different, the tool result has a
`reminder` field that Claude should pass on to the author. `open_project` and `server_status` use it to report the number of pairs waiting for an exchange,
also after changes made outside the server.
