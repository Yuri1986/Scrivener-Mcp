Many authors keep notes about their story world, such as characters, places and history, in a separate wiki. If yours is a folder of Markdown files (`.md`), the way Obsidian and similar programs keep them, Claude can read it and exchange articles with your Scrivener project.

You don't need a story wiki to use the server. If you have none, skip this page.

## Setting it up

In [appsettings.json](https://github.com/Yuri1986/scrivener-mcp/wiki/Settings):

```json
"WikiRoot": "C:\\Writing\\Wiki",
"WikiDialect": "wikilinks"
```

Choose `wikilinks` if your articles link to each other with `[[Castle]]`, and `markdown` if they use `[Castle](Castle.md)`. Restart Claude Desktop afterwards.

## Reading the wiki

This works with these two settings alone. Claude can list the articles, also by folder or tag, read them, and search them.

> Which articles are about places?

> Read the article about Anna and check whether chapter 3 contradicts it.

## Linking an article and a document

Exchanging needs [permission to write](https://github.com/Yuri1986/scrivener-mcp/wiki/Synopses-notes-and-metadata#allowing-claude-to-write) and a project closed in Scrivener.

- **Import:** "Import the article about Anna into the subfolder Characters." Claude creates a document in the "Wiki" folder of the binder.
- **Export:** "Export the document 'The Castle' to the wiki." Claude creates a new article from a document outside the manuscript. It never overwrites an existing article.

Either way the two are now linked. The server remembers the link in a short `scrivener:` block at the top of the article and in a custom field `WikiPath` of the document. Leave both alone. To end a link, ask Claude to unlink the document: the content stays on both sides.

| In Scrivener | In the article |
| --- | --- |
| text | text |
| title | `title`, or the file name |
| synopsis | `summary` |
| keywords | `tags` |

**The manuscript never goes to the wiki.** The server refuses to export a document from it, and a linked document that you move into the manuscript is no longer exchanged.

## Keeping both sides up to date

**Nothing synchronizes by itself.** When you change one side, the other keeps the old version until you ask. Claude reminds you when it notices a difference.

> What is the state of the wiki links?

| State | What changed | What to ask for |
| --- | --- | --- |
| in sync | nothing | |
| to pull | the article | "Pull the changes from the wiki" |
| to push | the document in Scrivener | "Push Anna to the wiki" |
| conflict | both | "Show me the differences" |
| broken | the link no longer works | see [Broken links](https://github.com/Yuri1986/scrivener-mcp/wiki/Story-wiki#broken-links) |

### Pull: from the wiki to Scrivener

Updates the text, synopsis and keywords of the document. The title in the binder stays as it is. You can pull one document or all at once.

Pull works only for documents in the "Wiki" folder. If you exported a document from another folder, move it there first in Scrivener. It refuses when the document has comments, footnotes or an image you inserted in Scrivener, because it would remove them.

### Push: from Scrivener to the wiki

The server treats the wiki as the source of truth, so a push takes two steps: Claude shows you what would change in the article, and writes only after you agree. Paragraphs you didn't change keep their original Markdown.

### When both sides changed

Nothing is overwritten. Ask Claude for the list of differences. It is numbered, and shows both versions of each place and which side changed it. Tell Claude which side to keep for each number:

> Keep 1 and 3 from the wiki, and 2 from Scrivener.

Claude then writes one common version to both sides. To keep one whole side, say so: "Keep everything from the wiki".

## Broken links

Claude says why a link is broken. The usual reasons:

| Reason | What to do |
| --- | --- |
| There is no such article | It was moved, renamed or deleted. Put it back, or unlink the document and import the article again. |
| The document is in the manuscript or in the trash | Move it back, or unlink it. |
| The front matter of the article is unreadable | Correct the block between the `---` lines at the top of the article. |
| The article doesn't point to this document | The `scrivener:` block was removed or changed. Unlink the document and import the article again. |
| The journal doesn't know the last exchange | The [backup folder](https://github.com/Yuri1986/scrivener-mcp/wiki/Backups-and-undo#where-the-backups-are) was changed or emptied. Unlink the document and import the article again. |

Before you import an article again, rename, move or delete the old document in Scrivener: the server refuses to import into a folder that already has a document with that title. Copy over any changes you made only in the old document.

## Good to know

- Everything can be [undone](https://github.com/Yuri1986/scrivener-mcp/wiki/Backups-and-undo), on both sides at once.
- If you save an article while the server is working on it, nothing is written, and Claude tries again.
- Don't put `BackupDirectory` inside the wiki folder. The server refuses it.
- What each kind of formatting becomes is in [Story wiki format](https://github.com/Yuri1986/scrivener-mcp/wiki/Story-wiki-format).
