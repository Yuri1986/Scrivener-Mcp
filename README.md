# Scrivener MCP (.NET 10)

A local [MCP](https://modelcontextprotocol.io) server that lets Claude work with your Scrivener 3 projects on Windows.
It is meant for novelists who use Claude Desktop.

- **Reads the whole project:** text, synopses, notes, comments, metadata and snapshots. You can ask where a character appears, what a chapter is about or how long each scene is.
- **Writes what surrounds the text**, if you allow it: synopses, notes, labels, keywords and new pages outside the manuscript.
- **Edits the manuscript only behind a second setting.** With the default settings the server changes nothing at all.
- **Exchanges articles about the story world** with a wiki kept as a folder of Markdown files.

It is one exe. It needs no .NET, Node or API key, and makes no network connections unless you use [updating](#updating).

> **Status: release candidate.** There is no stable version yet. Reading, writing and the wiki exchange were tested by hand with Scrivener 3.1.6 for Windows and Claude Desktop,
> the last time on 1.0.0-rc.4; later changes have passed the automated tests. Editing the manuscript (`edit_manuscript`) was never tested by hand, so try it on a copy of your project first.

## Before you start

- **You need** Windows (x64), Scrivener 3 and Claude Desktop. The server uses stdio, so other MCP clients should work too, but they are not tested.
  Projects made by older versions of Scrivener are refused, and projects from Scrivener for Mac are not tested.
- **Your text goes to Claude.** The server itself sends nothing anywhere, but whatever a tool returns becomes part of your conversation with Claude, like text you paste into it.
- **Keep your own backups.** The server backs up every file before it changes it, but that does not replace a backup of the project.

## Installation

1. Download `ScrivenerMcp-<version>-win-x64.zip` from [Releases](https://github.com/Yuri1986/scrivener-mcp/releases) and extract it to a permanent folder, e.g. `C:\Tools\ScrivenerMcp\`.
   Take the newest `rc` version; `dev` versions are nightly builds. You can also [build it yourself](#development).
2. In that folder copy `appsettings.example.json` as `appsettings.json`. Set `ProjectRoots` to the folder that holds your `.scriv` projects, and `WikiRoot` to your wiki.
   If you have no wiki, delete the `WikiRoot` line. Change `BackupDirectory` too, or delete that line to keep backups under `%LOCALAPPDATA%`. Leave `AllowWrites` as `false` for now.
3. Add the server to Claude Desktop. **Settings → Developer → Edit Config** opens `claude_desktop_config.json`:

   ```json
   {
     "mcpServers": {
       "scrivener": {
         "command": "C:\\Tools\\ScrivenerMcp\\ScrivenerMcp.exe",
         "args": []
       }
     }
   }
   ```

4. Quit Claude Desktop completely (from the system tray too) and start it again.
5. Ask: "What is the status of the Scrivener server and which projects do you see?"

**If Windows blocks the exe:** it is not signed. Smart App Control in Windows 11 may block it with a message that an Application Control policy
has blocked the file, and it does not allow an exception for a single program.

**If the server does not appear in Claude Desktop:** run `.\ScrivenerMcp.exe update --check` in its folder. When `appsettings.json` is invalid, it names the line near the error;
the server does not start with such a file. The configuration file itself can be in one of two places:

| Claude Desktop variant | Path |
| --- | --- |
| MSIX (Microsoft Store / new installer) | `%LOCALAPPDATA%\Packages\Claude_<id>\LocalCache\Roaming\Claude\claude_desktop_config.json` |
| Classic installer | `%APPDATA%\Claude\claude_desktop_config.json` |

`<id>` is the suffix of the MSIX package; find it with
`Get-ChildItem $env:LOCALAPPDATA\Packages -Filter 'Claude_*'`.

## First questions to try

- "Show the overview of my project with word counts."
- "Find every mention of Borys and list what we know about him."
- "Read chapter 3 and tell me where the timeline doesn't add up."
- With `AllowWrites`: "Write a synopsis for each scene that has none."
- With a wiki: "Import the article about Borys and tell me what differs from the manuscript."

## Tools

| Tool | What it does |
| --- | --- |
| `find_projects`, `open_project`, `server_status` | choosing a project from `ProjectRoots`, server status |
| `project_overview`, `get_binder` | project structure; an overview with word counts, synopses and first sentences |
| `read_document`, `read_folder` | content as Markdown with footnotes and comments |
| `search`, `find_mentions` | literal text; every sentence with a given name, including its inflected forms |
| `word_counts` | word counts as shown below Scrivener's editor |
| `get_metadata`, `list_metadata_definitions`, `query_by_metadata` | labels, statuses, keywords, custom fields |
| `export_outline` | the outline as a Markdown table or CSV |
| `list_snapshots`, `read_snapshot`, `compare_snapshot` | snapshots; word-by-word difference from the current version, without formatting |
| `verify_integrity` | missing and unreadable files, duplicate UUIDs, orphaned directories; repairs nothing |
| `wiki_list`, `wiki_read`, `wiki_search` | articles from the `WikiRoot` folder ([docs/WIKI-FORMAT.md](docs/WIKI-FORMAT.md)) |
| `set_synopsis`, `append_note` | a new synopsis; a dated section appended to the notes |
| `set_label`, `set_status`, `add_keywords`, `remove_keywords`, `set_custom_metadata` | metadata; only new keywords can be created automatically |
| `create_page`, `update_page` | Markdown pages in "Claude Folder" (`InboxFolderTitle`), always outside the manuscript |
| `edit_manuscript` | replaces one passage in the text of a manuscript document; works only with `AllowManuscriptEdits=true` ([details](#editing-the-manuscript)) |
| `import_from_wiki`, `export_to_wiki`, `unlink` | a document from an article, a new article from a document outside the manuscript, removing a link |
| `link_status` | state of the links: in sync, to pull, to push, conflict, broken |
| `pull_from_wiki`, `push_to_wiki` | updating a linked pair; push shows a preview first, and a conflict overwrites nothing |
| `resolve_differences` | a numbered list of the differences between a document and its article; writes the version you chose for each one to both sides |
| `undo_last_change` | undoes the last change written by the server |
| `install_update` | installs a newer version of the server; exists only with `CheckForUpdates=true` |

A document can be given by UUID, title or binder path. Long results are split into pages (`MaxResultChars`).
The server reads the files on disk, so it sees the state after Scrivener's last autosave. The project may be open meanwhile.

## Settings

```jsonc
{
  "ProjectRoots": [ "C:\\Writing" ],
  "AllowWrites": false,
  // true = Claude may also edit the text of the manuscript; works only together with "AllowWrites": true
  "AllowManuscriptEdits": false,
  "InboxFolderTitle": "Claude Folder",
  "BackupDirectory": "C:\\WritingBackup\\ScrivenerMcp",
  "MaxResultChars": 40000,
  "WikiRoot": "C:\\Writing\\Wiki",
  "WikiDialect": "markdown",
  "WikiFolderTitle": "Wiki",
  // true = Claude tells you about new versions and may install them with your consent
  "CheckForUpdates": false,
  // Which versions to install, also with the command "ScrivenerMcp.exe update":
  //   "stable" = stable versions only (e.g. 1.2.0)
  //   "rc"     = release candidates and stable versions (e.g. 1.2.0-rc.1)
  //   "dev"    = all versions, including nightly builds (e.g. 1.2.1-dev.3)
  "UpdateChannel": "stable"
}
```

Every setting can be overridden by an environment variable with the `SCRIVENERMCP_` prefix,
e.g. `SCRIVENERMCP_AllowWrites=true`, `SCRIVENERMCP_ProjectRoots__0=C:\Writing`. The meaning and default of each one is in [docs/spec.md](docs/spec.md#settings).

`BackupDirectory` must be a full path, and should be outside the project and outside any synced folder (OneDrive, Dropbox).
Restart Claude Desktop after a change.

## How writing works

Writing requires `AllowWrites=true` and a project that is closed in Scrivener. While `Files\user.lock` exists, the server refuses,
also after a Scrivener crash: in that case open the project and close it normally.

Every change is first prepared in memory and passes through `WritePolicy`. The server then copies the `.scrivx` and the files to be changed,
writes them atomically, verifies the result and adds an entry to the journal. If anything fails, it restores the state from before the change.
Along with the change it updates the `Files\search.indexes` index, so that the corkboard and search in Scrivener show the new state.
A write interrupted by the server shutting down is rolled back before the next change. Until then `open_project` warns that the project
may hold a part of that write: do not edit the project in Scrivener before the server's next write has settled it.
If the server reports that the record of an unfinished change cannot be read, it stops writing and names the file (`pending.json` in a backup folder).
Compare the project with the files next to it, then delete that `pending.json`.

Backups and `changelog.jsonl` are kept in `BackupDirectory\<project>-<identifier>\`, by default under `%LOCALAPPDATA%\ScrivenerMcp\backups`.
They contain text from the project. The server never deletes the journal or the backup of a change that is in the project.
A change that failed and was rolled back leaves no backup. If rolling back fails too, the backup stays and the message gives its path.

`undo_last_change` refuses when the changed files are newer than the server's write, so that it does not discard later work by the author.
The same holds for the wiki: if you save an article while the server is exchanging it, the server writes nothing and asks Claude to call the tool again.

The write rules apply only when Claude uses this server's tools. If you give Claude access to the project folder,
it can change files directly, bypassing `WritePolicy`. So do not attach the project folder to a conversation.

### Editing the manuscript

`edit_manuscript` is off by default. It needs **both** `"AllowWrites": true` and `"AllowManuscriptEdits": true`; a missing setting counts as `false`.
It works only on documents in the Draft/Manuscript folder. The text of your other documents (Research, your own folders) is not edited by any tool,
apart from the server's own pages and documents linked to the wiki.

Claude gives a passage that occurs once in the document and its new wording. The server changes only the words that differ, directly in
Scrivener's file, and leaves everything else as it was: fonts, bold and italics, styles, links, comments, footnotes, annotations, images and tables.
New words look like the ones they replace. The result shows the changed paragraphs before and after.

The server refuses instead of guessing when the change would:

- remove an image, or all the text a link, comment, footnote or annotation is attached to;
- replace in one go words with different formatting;
- add or remove items of a list or rows of a table, or join paragraphs with a different layout or style.

It cannot change formatting, and it cannot write into a document that has no text yet.
`undo_last_change` works as for other changes, but also needs `AllowManuscriptEdits`, because it changes the text too.
The server takes no snapshot in Scrivener; the previous version is in `BackupDirectory`.

### Pages and Markdown

`create_page` creates a document in the server's folder and adds that folder at the top level of the binder if it is missing. `update_page` changes
only pages created this way. It refuses when the author has changed the page since the server's last write (unless `overwrite=true`), and always when
the page has comments or footnotes.

Supported: paragraphs, lists, tables, bold, italics, `~~strikethrough~~`, `==highlights==`, `http(s)` links, and also headings, quotes and code if the project has styles for them
("Heading 1", "Heading 2", "Block Quote", "Code Block" and "Code Span" by default). Every non-empty line is a separate paragraph. Other syntax, such as images,
`[[links]]` and `###`, stays in the text literally. Wiki articles have more formatting: [docs/WIKI-FORMAT.md](docs/WIKI-FORMAT.md).

Logs: `%LOCALAPPDATA%\ScrivenerMcp\logs`. They name tools, operations, files and document identifiers, and never contain text from the project:
a refused request is logged without its message, which goes only to Claude.

## Updating

### From a terminal (always available)

```powershell
cd C:\Tools\ScrivenerMcp
.\ScrivenerMcp.exe update                  # the newest one according to UpdateChannel; --check only checks
.\ScrivenerMcp.exe update --channel rc     # a different channel than in the settings, once
.\ScrivenerMcp.exe update 1.2.0-rc.1       # the given version, which may be older
.\ScrivenerMcp.exe rollback                # back to the previous version
```

The new version runs after you quit Claude Desktop completely (from the system tray too) and start it again. Only
`ScrivenerMcp.exe` changes, and the previous one stays next to it as `ScrivenerMcp.previous.exe`. If the new one does not start at all, use
`.\ScrivenerMcp.previous.exe rollback`.

The default channel is `stable`, and it stays empty until the first stable version. Until then set `"UpdateChannel": "rc"`.

### Through Claude (opt-in)

With `"CheckForUpdates": true` the server checks GitHub at startup and every 12 hours. Claude mentions a new version in the result of the next tool
and in `server_status`, and with your consent calls `install_update` with the version number. `UpdateChannel` (`stable`, `rc`, `dev`) sets which versions
it may offer and install. `update` in the terminal uses the same setting. Being offline does not affect the rest of the server.

The server cannot tell your consent from a decision made by Claude. The consent is the Claude Desktop prompt asking about the use of `install_update`,
so do not set "always allow" for this tool.

### What is verified

The exe comes only from this repository's Releases. The server compares it with `SHA256SUMS.txt` and runs it as a trial before replacing anything.
This detects a damaged download and blocking by Windows, but not a tampered release: the checksum sits next to the file, and the exe is not signed.

No GitHub token is needed. If your `appsettings.json` still has a `GitHubToken` from the time when this repository was private, remove it:
GitHub rejects an expired token even where none is required.

## Problems and ideas

Open an [issue](https://github.com/Yuri1986/scrivener-mcp/issues). Do not paste text from your manuscript, and check a log for paths and titles before you attach it.
Report a vulnerability privately, as described in [SECURITY.md](SECURITY.md).

## Development

Building needs the .NET 10 SDK. On Windows `./publish.ps1` builds the exe and prints a ready snippet for `claude_desktop_config.json`.

| Where | What |
| --- | --- |
| Claude Code cloud session (Linux container) | code, system-independent tests, documentation, commits and PRs, following CI |
| GitHub Actions `windows-latest` | the full test suite, including the Windows-only tests; **the only authoritative source on whether everything works** |
| Author's computer (Windows) | manual test with Scrivener and Claude Desktop ([docs/MANUAL-TEST.md](docs/MANUAL-TEST.md)) |

The behaviour the tests cover is in [docs/spec.md](docs/spec.md), building and the test layers in [docs/testing.md](docs/testing.md),
and the decisions behind the setup in [docs/decisions/](docs/decisions/). Releases, versions and the workflows are described in
[docs/RELEASING.md](docs/RELEASING.md), the format of a Scrivener project on Windows in [docs/FORMAT.md](docs/FORMAT.md).

```bash
dotnet build
dotnet test                                        # outside Windows the Windows-only tests are reported as skipped
dotnet test --project tests/Scrivener.Tests.Integration --treenode-filter "/*/*/ForDraftContent/*"   # one test class
scripts/cleanup.sh                                 # dotnet format; on Windows: scripts/cleanup.ps1
```

The code style is the default `.editorconfig`, and CI fails on every rule in it (`dotnet format --verify-no-changes --severity info`).
The engineering rules are in [CLAUDE.md](CLAUDE.md), and the known deviations from them in [docs/solid-exceptions.md](docs/solid-exceptions.md).

The tests use TUnit on Microsoft Testing Platform (`global.json` → `test.runner`).
They are split into `Scrivener.Tests.Unit` (no files), `Scrivener.Tests.Integration` (a copy of the test project and
wikis in temp folders) and `Scrivener.Tests.E2E` (the server process over stdio), with shared fakes and helpers in
`Scrivener.Tests.Common`. Inside a project the folders are concern, then scenario: `Writing/WhenApplyingChange/ForDraftContent.cs`.
Mark a test that needs Windows with `[RunOn(OS.Windows)]`: outside Windows it is reported as skipped.

The projects target `net10.0`. `RuntimeIdentifier` (`win-x64`) is set only when publishing.
Windows-specific code goes behind an interface, with the implementation marked `[SupportedOSPlatform("windows")]`;
the platform analyzer (CA1416) is on, and warnings are errors.

## License and trademarks

MIT license, see [LICENSE](LICENSE).

This project is not affiliated with or endorsed by Literature & Latte Ltd.
Scrivener is a registered trademark of Literature & Latte Ltd.
