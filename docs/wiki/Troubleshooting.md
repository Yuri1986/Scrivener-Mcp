When the server refuses something, Claude gets a message with the reason. If Claude only says that it didn't work, ask: "What exactly did the server answer?"

## The server does not appear in Claude Desktop

1. Quit Claude Desktop completely, also from the system tray, and start it again.
2. Check the path in `claude_desktop_config.json`: it must point to `ScrivenerMcp.exe`, with every `\` written twice.
3. Check `appsettings.json`. The server doesn't start when the file is invalid. Open PowerShell and run:

   ```powershell
   cd C:\Tools\ScrivenerMcp
   .\ScrivenerMcp.exe update --check
   ```

   If the file is wrong, the answer names the line near the mistake. Usually it is a missing comma, a missing quotation mark or a single `\` in a path. This command also asks GitHub about new versions, but installs nothing.
4. `MaxResultChars` must be at least 200. A lower number also stops the server.
5. Check that you edited the right configuration file. Depending on how Claude Desktop was installed, it is in one of two places:

| Claude Desktop | Path |
| --- | --- |
| Microsoft Store or the new installer | `%LOCALAPPDATA%\Packages\Claude_<id>\LocalCache\Roaming\Claude\claude_desktop_config.json` |
| classic installer | `%APPDATA%\Claude\claude_desktop_config.json` |

To find `<id>`, run `Get-ChildItem $env:LOCALAPPDATA\Packages -Filter 'Claude_*'` in PowerShell.

## Windows blocks the exe

The exe is not signed. Smart App Control in Windows 11 may block it with a message that an Application Control policy has blocked the file. It doesn't allow an exception for a single program, so the server can't run while Smart App Control is on. Turning it off lowers the protection of the whole computer, so weigh that first.

## No project is found

- `ProjectRoots` must be the folder that **contains** your `.scriv` projects, or one above it.
- "The path lies outside ProjectRoots" means that the project is somewhere else. Add that folder in [Settings](https://github.com/Yuri1986/scrivener-mcp/wiki/Settings), or move the project.
- "No project is open" with a number above 1 means that there are several projects. Tell Claude which one to open.

## The project uses an older format

The server reads only Scrivener 3 projects. Make a copy of the project, open the copy in Scrivener 3, accept the conversion and close it.

## Claude doesn't see what I have just written

Claude sees the state after Scrivener's last autosave. Wait a few seconds or press **Ctrl+S**, and ask again.

## Write refused

| The message says | What to do |
| --- | --- |
| writes are disabled | Set `"AllowWrites": true` in [Settings](https://github.com/Yuri1986/scrivener-mcp/wiki/Settings) and restart Claude Desktop. |
| the project is open in Scrivener | Close the project in Scrivener and ask again. |
| `Files/user.lock` exists, although Scrivener is not running | Scrivener crashed, or the project is open on another computer. After a crash, open the project in Scrivener and close it normally. Don't delete the file by hand. |
| unknown version of the project format | The project comes from a version of Scrivener that this server doesn't know. Reading may work, writing is off. Please [report it](https://github.com/Yuri1986/scrivener-mcp/wiki/Reporting-issues). |
| … is in the manuscript, and editing its text is disabled | See [Editing the manuscript](https://github.com/Yuri1986/scrivener-mcp/wiki/Editing-the-manuscript#turning-it-on). |
| … is not in the manuscript | Claude tried to edit the text of one of your own documents outside the manuscript. The server never does that. |
| another server process is writing | Wait a moment and ask again. |

## An edit of the manuscript is refused

| The message says | What to do |
| --- | --- |
| the passage does not occur in the document | Claude quoted it inexactly. Ask it to read the document again. |
| the passage occurs more than once | Ask Claude to give a longer passage. |
| the words have more than one formatting | Ask Claude to make the change in smaller parts. |
| make this change in Scrivener | The change would affect a list, a table, an image or the layout. See [What it refuses](https://github.com/Yuri1986/scrivener-mcp/wiki/Editing-the-manuscript#what-it-refuses). |

## A page is not updated

You have edited it since Claude last wrote it, or it has comments, footnotes or images. See [Updating a page](https://github.com/Yuri1986/scrivener-mcp/wiki/Pages-from-Claude#updating-a-page).

## A change is not undone

The document has changed since then, usually because you edited it in Scrivener. The server doesn't erase newer work. The earlier version is in the [backup folder](https://github.com/Yuri1986/scrivener-mcp/wiki/Backups-and-undo#where-the-backups-are).

## Problems with BackupDirectory

It must be a full path, such as `C:\\WritingBackup\\ScrivenerMcp`, and lie outside the project and the story wiki.

## The story wiki doesn't work

- "WikiRoot is not configured": set it in [Settings](https://github.com/Yuri1986/scrivener-mcp/wiki/Settings).
- "The wiki directory does not exist": check the path.
- "Unknown wiki dialect": use `markdown` or `wikilinks`.
- "Not encoded in UTF-8": save the article again as UTF-8. In Notepad, choose the encoding in **Save as**.
- A broken link: see [Broken links](https://github.com/Yuri1986/scrivener-mcp/wiki/Story-wiki#broken-links).

## The update finds nothing

"This channel has no releases yet" means that the channel is `stable`, which is empty for now. Set `"UpdateChannel": "rc"`. See [Updating](https://github.com/Yuri1986/scrivener-mcp/wiki/Updating#before-the-first-update).

## The project is in OneDrive or Dropbox

The server works there, but warns you. A synchronized folder can create conflict copies while files are being written, and files that exist only in the cloud are slow to read. Set the folder to be always available on this computer, and wait until synchronizing has finished before you ask Claude to write.

## Logs

The logs are in `%LOCALAPPDATA%\ScrivenerMcp\logs`, one file a day. Paste that path into the address bar of File Explorer to open the folder. If nothing here helps, see [Reporting issues](https://github.com/Yuri1986/scrivener-mcp/wiki/Reporting-issues).
