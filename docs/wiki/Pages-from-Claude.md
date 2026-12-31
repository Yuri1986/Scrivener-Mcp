Claude can save longer results in your project as documents of their own: character sheets, timelines, lists of open questions, summaries.

They need [permission to write](https://github.com/Yuri1986/scrivener-mcp/wiki/Synopses-notes-and-metadata#allowing-claude-to-write) and a project that is closed in Scrivener.

## Where they go

New pages go to the folder "Claude Folder" at the top level of the binder, or to a subfolder of it. The server creates the folder with the first page. They never go to the manuscript, so they don't appear in the compiled book.

> Create a page "Timeline" with the events of the whole manuscript in order.

> Create a page "Character: Anna" in the subfolder "Characters".

The name of the folder is the setting [InboxFolderTitle](https://github.com/Yuri1986/scrivener-mcp/wiki/Settings).

## Updating a page

> Update the page "Timeline" with chapter 9.

The new content replaces the whole page. To protect your work, the server refuses when:

- **you have edited the page** since Claude last wrote it. Claude should then read your version and include it. It can overwrite your edits only if you agree;
- **the page has comments, footnotes or images.** Replacing the content would remove them, so Claude has to create a new page.

Claude can update only pages it created this way, and only while they are in its folder. It doesn't edit your own documents in Research or elsewhere. If you move a page out of "Claude Folder", it becomes an ordinary document of yours.

## Formatting

Claude writes pages in Markdown, and the server turns that into Scrivener formatting.

| Works | Notes |
| --- | --- |
| Paragraphs | every line that isn't empty is a separate paragraph |
| Lists | bulleted, numbered and nested |
| Tables | |
| `**bold**`, `*italics*`, `~~strikethrough~~`, `==highlight==` | |
| Links | addresses that start with `http://` or `https://` |
| `#` headings, `>` quotes, code | need a style in your project, see below |

Headings, quotes and code use the styles of your project, by default "Heading 1", "Heading 2", "Block Quote", "Code Block" and "Code Span". If your project has no style for something, such as a third level of headings (`###`), that text stays as typed, with its marks.

Other Markdown, such as images or `[[links]]`, stays in the text as typed. Articles from a [story wiki](https://github.com/Yuri1986/scrivener-mcp/wiki/Story-wiki-format) support more.
