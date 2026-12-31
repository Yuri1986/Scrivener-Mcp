Scrivener MCP lets Claude work with your Scrivener 3 projects on Windows. You talk to Claude as usual, and Claude reads your project through this server: a small program that runs on your own computer.

This wiki is the whole user guide. You don't need to know how to program to use it.

## What it can do

- **Read the whole project:** text, synopses, notes, comments, footnotes, metadata and snapshots. Ask where a character appears, what a chapter is about or how long each scene is. See [Reading and searching](https://github.com/Yuri1986/scrivener-mcp/wiki/Reading-and-searching).
- **Write what surrounds the text**, if you allow it: [synopses, notes, labels and keywords](https://github.com/Yuri1986/scrivener-mcp/wiki/Synopses-notes-and-metadata), and [new pages](https://github.com/Yuri1986/scrivener-mcp/wiki/Pages-from-Claude) outside the manuscript.
- **Edit the text of the manuscript**, if you allow that too, with a second setting. See [Editing the manuscript](https://github.com/Yuri1986/scrivener-mcp/wiki/Editing-the-manuscript).
- **Exchange articles about your story world** with a wiki kept as a folder of Markdown files. See [Story wiki](https://github.com/Yuri1986/scrivener-mcp/wiki/Story-wiki).

With the default settings the server only reads. It changes nothing.

## What it doesn't do

- It doesn't control Scrivener. It reads and writes the project's files, so it can't compile, print or press buttons for you.
- It doesn't write while the project is open in Scrivener.
- It doesn't move, rename or delete documents, and it doesn't change formatting in the manuscript.
- It doesn't read the content of PDF files and images in the Research folder. It says that it hasn't read them.
- It doesn't synchronize anything by itself. Every exchange with a story wiki is something you ask for.

## Status

The server is a **release candidate**: there is no stable version yet.

- Reading, writing and the story wiki were tested by hand with Scrivener 3.1.6 for Windows and Claude Desktop, the last time on version 1.0.0-rc.4. Later changes have passed the automated tests.
- Editing the manuscript was never tested by hand in Scrivener. Try it on a copy of your project first.
- Projects from Scrivener for Mac, and MCP clients other than Claude Desktop, are not tested.

## Where to start

1. [Install the server](https://github.com/Yuri1986/scrivener-mcp/wiki/Installation) and connect it to Claude Desktop.
2. Try the questions in [First steps](https://github.com/Yuri1986/scrivener-mcp/wiki/First-steps). Everything there works without permission to write.
3. When you want Claude to write, read [Backups and undo](https://github.com/Yuri1986/scrivener-mcp/wiki/Backups-and-undo) first, then turn on `AllowWrites` in [Settings](https://github.com/Yuri1986/scrivener-mcp/wiki/Settings).

If something doesn't work, see [Troubleshooting](https://github.com/Yuri1986/scrivener-mcp/wiki/Troubleshooting).

## About this wiki

The pages are kept in the repository, in [docs/wiki](https://github.com/Yuri1986/scrivener-mcp/tree/main/docs/wiki), and published from there. To suggest a correction, open an [issue](https://github.com/Yuri1986/scrivener-mcp/issues).

This project is not affiliated with or endorsed by Literature & Latte Ltd. Scrivener is a registered trademark of Literature & Latte Ltd.
