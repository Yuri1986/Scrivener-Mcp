## What you need

- Windows, 64-bit (x64).
- Scrivener 3 for Windows. Projects made by older versions of Scrivener are refused until you convert a copy: see [Troubleshooting](https://github.com/Yuri1986/scrivener-mcp/wiki/Troubleshooting#the-project-uses-an-older-format).
- Claude Desktop. The server uses the standard stdio connection, so other MCP clients should work too, but they are not tested.

The server is one exe file. It needs no .NET, no Node and no API key.

## Step 1: Download the server

1. Open [Releases](https://github.com/Yuri1986/scrivener-mcp/releases) and download `ScrivenerMcp-<version>-win-x64.zip`. Take the newest version with `rc` in its number. Versions with `dev` are nightly builds.
2. Extract the zip to a folder where it can stay, for example `C:\Tools\ScrivenerMcp\`. Claude Desktop starts the server from there every time.

## Step 2: Create the settings file

1. In that folder, copy `appsettings.example.json` and name the copy `appsettings.json`.
2. Open `appsettings.json` in Notepad and change these lines:

| Setting | What to do |
| --- | --- |
| `ProjectRoots` | The folder that holds your `.scriv` projects. The server can't see anything outside it. |
| `WikiRoot` | The folder of your [story wiki](https://github.com/Yuri1986/scrivener-mcp/wiki/Story-wiki). If you have none, delete the line. |
| `BackupDirectory` | A folder for backups, outside your projects and outside OneDrive or Dropbox. If you delete the line, backups go to `%LOCALAPPDATA%\ScrivenerMcp\backups`. |
| `AllowWrites` | Leave it as `false` for now. |

In this file every `\` in a path is written twice: `C:\\Writing`. The smallest file that works is:

```json
{
  "ProjectRoots": [ "C:\\Writing" ]
}
```

All settings are described in [Settings](https://github.com/Yuri1986/scrivener-mcp/wiki/Settings).

## Step 3: Connect it to Claude Desktop

1. In Claude Desktop choose **Settings → Developer → Edit Config**. It shows the file `claude_desktop_config.json`.
2. Open the file in Notepad and add the server:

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

If the file already has an `mcpServers` section with other servers, add only the `"scrivener": { … }` part inside it, separated by a comma. Keep the rest of the file as it is.

3. Quit Claude Desktop completely. Closing the window is not enough: right-click its icon in the system tray and quit it there. Then start it again.

## Step 4: Check that it works

Ask Claude:

> What is the status of the Scrivener server and which projects do you see?

Claude should name the version of the server and list the projects in your folder. Continue with [First steps](https://github.com/Yuri1986/scrivener-mcp/wiki/First-steps).

If the server doesn't appear, or Windows blocks the exe, see [Troubleshooting](https://github.com/Yuri1986/scrivener-mcp/wiki/Troubleshooting).

## Removing the server

1. Delete the `scrivener` part from `claude_desktop_config.json` and restart Claude Desktop.
2. Delete the folder with the exe.
3. The backups and logs stay in `BackupDirectory` and in `%LOCALAPPDATA%\ScrivenerMcp`. They contain text from your projects or their names, so delete them too if you don't need them. Without the backups you can't undo the server's earlier changes.

## Building it yourself

If you prefer to build the exe from the source code, see [docs/testing.md](https://github.com/Yuri1986/scrivener-mcp/blob/main/docs/testing.md) in the repository.
