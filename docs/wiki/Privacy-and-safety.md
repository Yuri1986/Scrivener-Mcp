## Where your text goes

- **The server sends nothing anywhere.** It runs on your computer and makes no network connections, except when you use [updating](https://github.com/Yuri1986/scrivener-mcp/wiki/Updating). An update only downloads from GitHub.
- **Claude receives what the server reads.** When Claude reads a chapter, that text becomes part of your conversation, just as if you had pasted it. What Anthropic does with conversations depends on your plan and your privacy settings in Claude.

If a text must not leave your computer, don't put that project in [ProjectRoots](https://github.com/Yuri1986/scrivener-mcp/wiki/Settings).

## What the server can reach

- Projects inside `ProjectRoots`. It opens nothing outside those folders.
- Articles inside `WikiRoot`.
- Its own folders for backups and logs.

To keep a project out of Claude's reach, keep it in another folder.

## What protects your manuscript

- Writing is off by default. Editing the text of the manuscript needs [a second setting](https://github.com/Yuri1986/scrivener-mcp/wiki/Editing-the-manuscript).
- The rules are in the program, not in instructions to Claude. If Claude asks for something that isn't allowed, the server refuses.
- The manuscript is recognised by its type in the project, so renaming the folder doesn't change anything.
- Every change is [backed up](https://github.com/Yuri1986/scrivener-mcp/wiki/Backups-and-undo) and can be undone.

## Don't give Claude the project folder directly

These rules apply only when Claude uses this server. If you also give Claude access to the project folder in another way, such as a file-system tool or an attached folder, it can change the files directly, with no checks and no backup. So don't attach the project folder to a conversation.

## Instructions hidden in documents

Text in your project or wiki that came from somewhere else, such as a web page pasted into Research, may contain sentences that look like instructions to Claude. Read the permission prompts of tools that write, and don't allow them permanently if you keep such material.

## Files with your text on this computer

| Folder | What it holds |
| --- | --- |
| `BackupDirectory` | copies of changed files and a journal: **text from your project** |
| `%LOCALAPPDATA%\ScrivenerMcp\logs` | names of tools, file paths, titles and identifiers, but no text from the project |

## Security problems

Report a vulnerability privately, as described in [SECURITY.md](https://github.com/Yuri1986/scrivener-mcp/blob/main/SECURITY.md), not in a public issue.
