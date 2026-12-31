This page assumes that the server is [installed](https://github.com/Yuri1986/scrivener-mcp/wiki/Installation). Everything here only reads your project.

## Choosing a project

If your project folder holds one project, you don't need to choose: Claude opens it by itself. With several, say which one you mean:

> Open the project "The Castle".

The choice lasts until you switch to another project or restart Claude Desktop.

## Questions to try

You can ask in any language. You don't need to know the names of the server's tools.

- "Show the overview of my project with word counts."
- "Read chapter 3 and tell me where the timeline doesn't add up."
- "Find every mention of Borys and list what we know about him."
- "Which scenes have the status 'To do'?"
- "Which scenes have no synopsis?"
- "Compare the snapshot 'Before the edit' of scene 5 with the current version."

After you [allow writing](https://github.com/Yuri1986/scrivener-mcp/wiki/Synopses-notes-and-metadata#allowing-claude-to-write):

- "Write a synopsis for each scene that has none."
- "Create a page with a list of all characters and where each one first appears."

With a [story wiki](https://github.com/Yuri1986/scrivener-mcp/wiki/Story-wiki):

- "Import the article about Borys and tell me what differs from the manuscript."

## Pointing at a document

Name a document in one of these ways:

- **By title:** "Scene 1".
- **By its path in the binder:** "Draft/Chapter 1/Scene 1". Use this when several documents have the same title.
- **By UUID:** the identifier that Claude sees in the binder. Claude uses it by itself when a title is ambiguous.

When a title matches several documents, the server doesn't guess. It lists them, and Claude picks the right one or asks you.

## Working with Scrivener open

You can keep the project open in Scrivener while Claude **reads**. Claude sees the files on the disk, so it sees the state after Scrivener's last autosave. If you have just typed something, wait a few seconds or save with **Ctrl+S**.

For **writing**, close the project in Scrivener first. The server refuses to write while it is open.

## Long projects

A long result comes in pages, and Claude asks for the next one when it needs it. For a whole novel this takes many steps and a large part of the conversation. It works better to go from the general to the specific:

1. Ask for the overview: it shows the structure, word counts, synopses and first sentences.
2. Ask about one chapter, or search for a name.
3. Ask Claude to save its findings as [a page](https://github.com/Yuri1986/scrivener-mcp/wiki/Pages-from-Claude) or as notes, so that the next conversation can start from them.

## Permission prompts

Claude Desktop asks before it uses a tool. Tools that only read are safe to allow permanently. For tools that write, a prompt each time is a useful last check. [Tool reference](https://github.com/Yuri1986/scrivener-mcp/wiki/Tool-reference) shows which ones write.
