An update replaces only `ScrivenerMcp.exe`. Your settings, backups and projects stay as they are, and the previous version is kept next to the new one.

## Before the first update

Until there is a stable version, the default channel is empty. Set this in [appsettings.json](https://github.com/Yuri1986/scrivener-mcp/wiki/Settings):

```json
"UpdateChannel": "rc"
```

## Channels

| `UpdateChannel` | What you get |
| --- | --- |
| `stable` | stable versions only, such as 1.2.0. **Empty for now.** |
| `rc` | release candidates, such as 1.2.0-rc.1, and stable versions |
| `dev` | everything, including nightly builds that nobody has tested by hand |

## From a terminal

This always works, whatever the settings are. Open PowerShell and type:

```powershell
cd C:\Tools\ScrivenerMcp
.\ScrivenerMcp.exe update
```

Then quit Claude Desktop completely, also from the system tray, and start it again.

| Command | What it does |
| --- | --- |
| `.\ScrivenerMcp.exe update` | installs the newest version of your channel |
| `.\ScrivenerMcp.exe update --check` | only says whether there is one |
| `.\ScrivenerMcp.exe update --channel rc` | uses another channel this time only |
| `.\ScrivenerMcp.exe update 1.2.0-rc.1` | installs that version, also an older one |
| `.\ScrivenerMcp.exe rollback` | goes back to the previous version |
| `.\ScrivenerMcp.exe --version` | shows the version |

## Through Claude

With `"CheckForUpdates": true` the server looks for a new version when it starts and every 12 hours. Claude tells you about it, summarizes the changes and asks whether to install it. This is off by default, and it is the only case in which the running server uses the internet.

The server can't tell your consent from a decision made by Claude. The real consent is the permission prompt that Claude Desktop shows for `install_update`, so **don't set "always allow" for this tool**.

## Going back

```powershell
.\ScrivenerMcp.exe rollback
```

If the new version doesn't start at all, use the copy of the old one:

```powershell
.\ScrivenerMcp.previous.exe rollback
```

Restart Claude Desktop afterwards. Only one previous version is kept. When a stable version comes out, the `rc` and `dev` versions it replaces disappear from GitHub.

## By hand

You can also download the zip from [Releases](https://github.com/Yuri1986/scrivener-mcp/releases), quit Claude Desktop and extract the zip over the old files. It doesn't contain `appsettings.json`, so your settings stay.

## What is checked

The server downloads only from the Releases of this repository. It compares the file with the published checksum and test-runs it before it replaces anything. This detects a damaged download, or a file that Windows blocks. It doesn't protect against a tampered release, because the checksum is published in the same place and the exe is not signed.
