# Scrivener MCP — Product spec

What the server does, as a contract that the tests cover. How to install and use it is in the [wiki](https://github.com/Yuri1986/scrivener-mcp/wiki),
whose source is [wiki/](wiki/);
the engineering rules are in [CLAUDE.md](../CLAUDE.md), the decisions behind them in [decisions/](decisions/).
When behaviour changes, this file and the wiki pages in `docs/wiki/` change in the same pull request.

## Stack

- .NET 10, one self-contained exe for Windows x64 (`ScrivenerMcp.exe`), MCP over stdio.
- Scrivener 3 for Windows projects (`.scriv` folders), read and written as files; Scrivener itself is never automated.
- A wiki is a folder of Markdown files (`WikiRoot`), in one of the dialects of [WIKI-FORMAT.md](WIKI-FORMAT.md).
- Scrivener's file format is described only in [FORMAT.md](FORMAT.md), from a test project made in Scrivener.

## Purpose and limits

The server helps a novelist work with an MCP client such as Claude Desktop. It reads the whole project. It writes
supporting information: synopses, notes, metadata, and its own pages outside the manuscript. It edits the text of the
manuscript only when a separate setting allows it. It exchanges articles
about the story world with the wiki.

1. **The manuscript is changed only when the author allows it.** Without `AllowManuscriptEdits=true` no tool changes the
   content of a document in the Draft folder, which is recognised by the type of the binder item, not by its title. With
   it, only `edit_manuscript` does, and only the text. `WritePolicy` refuses everything else, whatever the tool.
   A Draft folder protects what is in it also when a damaged binder has it below the top level.
2. **The wiki is the source of truth** for articles. Pulling from it is routine; pushing to an existing article needs
   `confirm=true` after a preview. A conflict overwrites nothing.
3. **No network and no API keys**, except the update from this repository's Releases, which is off by default.
4. **stdout carries only the MCP protocol.** Logs go to stderr and to `%LOCALAPPDATA%\ScrivenerMcp\logs`.
   Text from the project never reaches the log. A request a tool refuses is logged as the tool's name and the kind of
   refusal; the message itself goes only to the client.

## Settings

Settings come from `appsettings.json` beside the exe, and each can be overridden by an environment variable with the
`SCRIVENERMCP_` prefix. The wiki shows an [example file](https://github.com/Yuri1986/scrivener-mcp/wiki/Settings#example).

| Setting | Meaning | Default |
| --- | --- | --- |
| `ProjectRoots` | folders in which projects may be opened; nothing outside them is read | none |
| `AllowWrites` | whether any writing tool may write | `false` |
| `AllowManuscriptEdits` | whether `edit_manuscript` may change the text of the manuscript; needs `AllowWrites` too | `false` |
| `InboxFolderTitle` | the binder folder for pages the server creates; versions up to 1.0.0-rc.1 used "Od Claude" by default | `Claude Folder` |
| `BackupDirectory` | backups and the change journal, per project; a full path outside the project and the wiki | under `%LOCALAPPDATA%\ScrivenerMcp\backups` |
| `MaxResultChars` | the size of one page of a long result | `40000` |
| `WikiRoot`, `WikiDialect`, `WikiFolderTitle` | the wiki folder, its link syntax, and the binder folder for imported articles | none, `markdown`, `Wiki` |
| `CheckForUpdates`, `UpdateChannel`, `GitHubToken` | the opt-in update check, the kinds of version it offers, and a token, needed only for a private repository | `false`, `stable`, none |

## Reading

- A project is chosen with `find_projects` and `open_project`, only inside `ProjectRoots`. A project in an older
  format than Scrivener 3 is refused with a message that says so.
- A document is named by UUID, title or binder path. Text is returned as Markdown with footnotes and comments.
  PDF and image documents are reported as not read.
- Reading works while the project is open in Scrivener and changes no file. The server sees the state of the last
  autosave.
- Long results are split into pages of `MaxResultChars`.
- Word counts match the counter below Scrivener's editor.
- `verify_integrity` reports missing and unreadable files, duplicate UUIDs and orphaned folders, and repairs nothing.
- Snapshots can be listed, read and compared word by word with the current text, without formatting.

## Writing

A write happens only when all of these hold; otherwise the tool refuses and changes nothing:

- `AllowWrites=true`;
- the project is closed in Scrivener: while `Files\user.lock` exists the server refuses, also after a Scrivener
  crash. The server never deletes the lock;
- the target passes `WritePolicy`: not the content of a document in the Draft folder, except for `edit_manuscript`, and for `update_page` only a page the server created.

Every write is one transaction: the change is prepared in memory, the files to be changed are backed up, written
atomically and validated, and an entry goes to the change journal. If any step fails, the files are restored from the
backup, and the server checks that every file has its earlier content before it gives the backup up. When the restore
fails too, the backup stays and the message gives its path. The search index (`Files\search.indexes`) is updated with
the change, and `Files\Data\docs.checksum` gets the checksums of the files the change writes and nothing else. A store
never writes over a file it could not read. Every write, rollback and recovery is logged with the
change, the operation and the document's identifier, never with text.

- A backup file, the mark of a change in progress and a journal entry are each written whole or not at all, so a full
  disk leaves nothing half-written behind and does not block the next write.
- A write interrupted by the server stopping is rolled back before the next change. Until then `open_project` warns
  that the project may hold a part of that write. The roll-back is refused when a file has changed since then.
- A mark of a change in progress that cannot be read stops every write and undo with a message that names the file.
  The server does not guess what that change did; the author compares the project with the backup and deletes the mark.

- `undo_last_change` restores the files of the last change, and refuses when they are newer than the server's write.
- `update_page` refuses when the author changed the page after the server's last write, unless `overwrite=true`, and
  always when the page has comments or footnotes.
- `edit_manuscript` replaces a passage that occurs exactly once in a document of the Draft folder. It needs
  `AllowManuscriptEdits=true` as well, and so does undoing it. Only the characters that differ change in the RTF file. It
  is refused when anything but text would change, when all the text of a link, comment, footnote or annotation would go,
  when the replaced words differ in formatting, and when list items, table rows or paragraphs of a different layout or
  style would be added, removed or joined. The result is the changed paragraphs as Markdown, before and after.
- Only new keywords are created automatically; labels, statuses and custom fields must exist.
- Backups and the journal contain text from the project. The server never deletes the journal or the backup of a
  change that is in the project. A change that was rolled back, or that stopped before its first write, leaves no backup.
- A date in a custom field is midnight of that day in the time zone of the computer's clock.

## Wiki

- `wiki_list`, `wiki_read` and `wiki_search` read articles under `WikiRoot` and nothing outside it.
- `import_from_wiki` makes a document from an article; `export_to_wiki` makes a new article from a document outside
  the manuscript; `unlink` removes the link. One transaction covers the project and the wiki file.
- `link_status` says for each linked pair: in sync, to pull, to push, conflict or broken. Links survive moving the
  project to another folder.
- `pull_from_wiki` updates the document from the article. `push_to_wiki` shows a diff first and writes only with
  `confirm=true`. When both sides changed, nothing is overwritten or written unless forced.
- `resolve_differences` lists the differences between the two sides with a number, both versions and the side that
  changed. The author chooses a side for each, and one common version is written to both sides in one transaction. It is
  refused when a choice is missing or when either side has changed since the list.
- Paragraphs the author did not change keep their original Markdown on the way back.
- Every write to an article is made from the file the server read. When the article was saved in the wiki in between,
  nothing is written, on either side, and the tool asks to be called again.
- A document moved into the Draft folder is never exchanged again.

## Updates

- `ScrivenerMcp.exe update` (with `--check`, `--channel`, or a version) and `rollback` always work in a terminal.
  With an invalid `appsettings.json`, `update` skips the file and names the line near the error, without quoting its content.
- With `CheckForUpdates=true` the server checks at startup and every 12 hours, mentions a newer version in tool
  results and `server_status`, and offers `install_update`. Being offline affects nothing else.
- A download is checked against `SHA256SUMS.txt` and run as a trial before the exe is replaced. The previous exe stays
  as `ScrivenerMcp.previous.exe`.
- `GitHubToken` never appears in logs, messages or tool results.

## Tool contracts

- The tools and what each does are listed in the wiki, [Tool reference](https://github.com/Yuri1986/scrivener-mcp/wiki/Tool-reference). A tool's name, parameters and description change
  only as a deliberate behaviour change.
- Every tool carries the annotations `ReadOnly`, `Destructive`, `Idempotent` and `OpenWorld=false`
  (`install_update`: `OpenWorld=true`).
- Results are JSON without escaping of non-ASCII characters.
- A request the server refuses comes back as an error result of the tool with a message for the author. Every tool
  refuses the same way: the text is `An error occurred invoking '<tool>': <message>`.
