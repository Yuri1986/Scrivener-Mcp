> **Not yet tested by hand.** This function has passed the automated tests, but nobody has checked it in Scrivener yet. Try it on a copy of your project first.

By default Claude can't change a word of your manuscript, even with `AllowWrites` on. This page is about lifting that limit.

## Turning it on

Set **both** of these in [appsettings.json](https://github.com/Yuri1986/scrivener-mcp/wiki/Settings) and restart Claude Desktop:

```json
"AllowWrites": true,
"AllowManuscriptEdits": true
```

The project must be closed in Scrivener.

If you only want advice about your text, leave this off. Claude can read a chapter and suggest changes without it.

## How it works

Claude gives a passage from one document and its new wording. The server changes only the words that differ, directly in Scrivener's file. Fonts, bold, italics, styles, links, comments, footnotes, annotations, images and tables stay as they were. New words look like the ones they replace.

> In scene 3 change "the old lighthouse" to "the ruined lighthouse".

> Fix the typos in chapter 2. Show me the list first.

The result shows the changed paragraphs before and after. Check them.

## What it refuses

The server refuses instead of guessing. It doesn't make a change that would:

- remove an image, or all the text that a link, comment, footnote or annotation is attached to;
- replace, in one go, words with different formatting. Claude can do it in smaller parts;
- add or remove list items or table rows;
- join paragraphs with a different layout or style.

It also can't:

- change formatting;
- write into a document that has no text yet. Type the first words in Scrivener;
- change a passage that occurs more than once in the document. Claude then has to give a longer one, with the words around it.

It works only on documents in the manuscript folder (Draft). No setting lets Claude edit the text of your own documents in Research or other folders.

## Taking a change back

"Undo the last change" works here too, as long as `AllowManuscriptEdits` is still on. See [Backups and undo](https://github.com/Yuri1986/scrivener-mcp/wiki/Backups-and-undo).

The server doesn't take a snapshot in Scrivener. Before a larger edit, take one yourself (**Documents → Snapshots**), close the project, and compare afterwards: "Compare scene 3 with the last snapshot".
