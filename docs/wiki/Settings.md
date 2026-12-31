The settings are in `appsettings.json`, next to `ScrivenerMcp.exe`. The server reads them when it starts, so **quit Claude Desktop completely and start it again after every change**.

A setting you leave out has its default value.

## All settings

| Setting | What it does | Default |
| --- | --- | --- |
| `ProjectRoots` | Folders in which projects may be opened, including their subfolders. The server opens no project outside them. | none, so no project is available |
| `AllowWrites` | `true` lets Claude write to your projects and your story wiki. | `false` |
| `AllowManuscriptEdits` | `true` also lets Claude [edit the text of the manuscript](https://github.com/Yuri1986/scrivener-mcp/wiki/Editing-the-manuscript). Works only together with `"AllowWrites": true`. | `false` |
| `InboxFolderTitle` | The binder folder for [pages that Claude creates](https://github.com/Yuri1986/scrivener-mcp/wiki/Pages-from-Claude). | `Claude Folder` |
| `BackupDirectory` | Where [backups](https://github.com/Yuri1986/scrivener-mcp/wiki/Backups-and-undo) and the change journal are kept. A full path, outside the project and the story wiki. | `%LOCALAPPDATA%\ScrivenerMcp\backups` |
| `MaxResultChars` | How many characters one page of a long result has. At least 200. | `40000` |
| `WikiRoot` | The folder of your [story wiki](https://github.com/Yuri1986/scrivener-mcp/wiki/Story-wiki). | none, so the wiki tools are not available |
| `WikiDialect` | How links between articles are written: `markdown` or `wikilinks`. See [Story wiki format](https://github.com/Yuri1986/scrivener-mcp/wiki/Story-wiki-format#links). | `markdown` |
| `WikiFolderTitle` | The binder folder for articles imported from the story wiki. | `Wiki` |
| `CheckForUpdates` | `true` lets the server look for new versions and lets Claude install them with your consent. See [Updating](https://github.com/Yuri1986/scrivener-mcp/wiki/Updating#through-claude). | `false` |
| `UpdateChannel` | Which versions to install: `stable`, `rc` or `dev`. See [Updating](https://github.com/Yuri1986/scrivener-mcp/wiki/Updating#channels). | `stable` |

There is also `GitHubToken`, which was needed only while the repository was private. If your file still has it, remove it: GitHub rejects an expired token even where none is required.

## Example

```jsonc
{
  "ProjectRoots": [ "C:\\Writing" ],
  "AllowWrites": false,
  "AllowManuscriptEdits": false,
  "InboxFolderTitle": "Claude Folder",
  "BackupDirectory": "C:\\WritingBackup\\ScrivenerMcp",
  "MaxResultChars": 40000,
  "WikiRoot": "C:\\Writing\\Wiki",
  "WikiDialect": "markdown",
  "WikiFolderTitle": "Wiki",
  "CheckForUpdates": false,
  "UpdateChannel": "rc"
}
```

## Rules for this file

- Write every `\` in a path twice: `C:\\Writing`.
- Put a comma between settings.
- `true` and `false` have no quotation marks.
- For several project folders, list them: `"ProjectRoots": [ "C:\\Writing", "D:\\Novels" ]`.
- Lines that start with `//` are comments, and the server ignores them.

With an invalid file the server doesn't start. To find the line with the mistake, see [Troubleshooting](https://github.com/Yuri1986/scrivener-mcp/wiki/Troubleshooting#the-server-does-not-appear-in-claude-desktop).

## Choosing the backup folder

- Keep it outside OneDrive, Dropbox and similar folders, because they may hold or change files while the server writes.
- Don't change it without a reason. Undo and the exchange with a story wiki rely on what is stored there. If you do change it, move the old content to the new place.

## If you rename a folder in Scrivener

The server recognises its own folders by their titles. If you rename "Claude Folder" or "Wiki" in the binder, change `InboxFolderTitle` or `WikiFolderTitle` to the same name. Otherwise the server creates a new folder next time and stops updating the documents in the renamed one.

The manuscript is different: the server recognises it by its type, whatever its title is.

## Environment variables

Every setting can also come from an environment variable with the prefix `SCRIVENERMCP_`, which wins over the file. For example `SCRIVENERMCP_AllowWrites=true`, or `SCRIVENERMCP_ProjectRoots__0=C:\Writing` for the first folder of a list. Most people don't need this.
