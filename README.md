# Scrivener MCP (.NET 10)

A local [MCP](https://modelcontextprotocol.io) server that lets Claude work with your Scrivener 3 projects on Windows.
It is meant for novelists who use Claude Desktop.

**The user guide is in the [wiki](https://github.com/Yuri1986/scrivener-mcp/wiki).** Start with [Installation](https://github.com/Yuri1986/scrivener-mcp/wiki/Installation).

> **Status: release candidate.** There is no stable version yet. Reading, writing and the wiki exchange were tested by hand with Scrivener 3.1.6 for Windows and Claude Desktop,
> the last time on 1.0.0-rc.4; later changes have passed the automated tests. Editing the manuscript (`edit_manuscript`) was never tested by hand, so try it on a copy of your project first.

## What it can do

- **[Read the whole project](https://github.com/Yuri1986/scrivener-mcp/wiki/Reading-and-searching):** text, synopses, notes, comments, metadata and snapshots. Ask where a character appears, what a chapter is about or how long each scene is.
- **[Write what surrounds the text](https://github.com/Yuri1986/scrivener-mcp/wiki/Synopses-notes-and-metadata)**, if you allow it: synopses, notes, labels, keywords and [new pages](https://github.com/Yuri1986/scrivener-mcp/wiki/Pages-from-Claude) outside the manuscript.
- **[Edit the manuscript](https://github.com/Yuri1986/scrivener-mcp/wiki/Editing-the-manuscript)** only behind a second setting. With the default settings the server changes nothing at all.
- **[Exchange articles about the story world](https://github.com/Yuri1986/scrivener-mcp/wiki/Story-wiki)** with a wiki kept as a folder of Markdown files.
- **[Back up every change and undo it](https://github.com/Yuri1986/scrivener-mcp/wiki/Backups-and-undo).**

All 40 tools are listed in the [Tool reference](https://github.com/Yuri1986/scrivener-mcp/wiki/Tool-reference).

## What you need

- Windows (x64)
- Scrivener 3 for Windows. Projects made by older versions of Scrivener are refused, and projects from Scrivener for Mac are not tested.
- Claude Desktop. Other MCP clients that use stdio should work too, but they are not tested.

The server is one exe. It needs no .NET, Node or API key, and makes no network connections unless you use [updating](https://github.com/Yuri1986/scrivener-mcp/wiki/Updating).
The exe is not signed, and Smart App Control in Windows 11 [may block it](https://github.com/Yuri1986/scrivener-mcp/wiki/Troubleshooting#windows-blocks-the-exe).

## Before you start

- **Your text goes to Claude.** The server itself sends nothing anywhere, but whatever it reads for Claude becomes part of your conversation. See [Privacy and safety](https://github.com/Yuri1986/scrivener-mcp/wiki/Privacy-and-safety).
- **Keep your own backups.** The server backs up every file before it changes it, but that does not replace a backup of the project.

## Problems and ideas

See [Troubleshooting](https://github.com/Yuri1986/scrivener-mcp/wiki/Troubleshooting) and [Reporting issues](https://github.com/Yuri1986/scrivener-mcp/wiki/Reporting-issues). Do not paste text from your manuscript into an issue.
Report a vulnerability privately, as described in [SECURITY.md](SECURITY.md).

## Development

The behaviour is specified in [docs/spec.md](docs/spec.md), building and testing are described in [docs/testing.md](docs/testing.md), releases in [docs/RELEASING.md](docs/RELEASING.md),
and the engineering rules in [CLAUDE.md](CLAUDE.md). The wiki is written in [docs/wiki](docs/wiki) and published from there.

## License and trademarks

MIT license, see [LICENSE](LICENSE).

This project is not affiliated with or endorsed by Literature & Latte Ltd.
Scrivener is a registered trademark of Literature & Latte Ltd.
