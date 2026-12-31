Found a mistake or have an idea? Open an [issue](https://github.com/Yuri1986/scrivener-mcp/issues/new/choose) and choose the bug report or the feature request. You need a free GitHub account. Check [Troubleshooting](https://github.com/Yuri1986/scrivener-mcp/wiki/Troubleshooting) first.

**Issues are public.** Don't paste text from your manuscript, and don't attach your project.

## What to include in a bug report

| Field | Where to find it |
| --- | --- |
| What you asked Claude to do | Copy your request, without private details. |
| What the server answered | Ask Claude: "What exactly did the server answer?" |
| What you expected | In your own words. |
| Server version | Ask Claude for the server status, or run `.\ScrivenerMcp.exe --version`. |
| Scrivener version | **Help → About Scrivener** |
| Windows version | Press **Win+R** and type `winver`. |
| MCP client | Usually Claude Desktop. |

The most helpful report describes how to repeat the problem in a small, made-up project.

## Attaching the log

The logs are in `%LOCALAPPDATA%\ScrivenerMcp\logs`, one file a day. They don't contain text from your project, but they can contain folder paths, with your Windows user name, and titles. Open the file in Notepad, copy only the lines from the time of the problem, and replace names you don't want to publish.

## Security problems

Don't open a public issue for a vulnerability. Report it privately, as described in [SECURITY.md](https://github.com/Yuri1986/scrivener-mcp/blob/main/SECURITY.md).
