How a [story wiki](https://github.com/Yuri1986/scrivener-mcp/wiki/Story-wiki) must look, and what happens to an article on its way to Scrivener and back. The full rules, with rare cases, are in [docs/WIKI-FORMAT.md](https://github.com/Yuri1986/scrivener-mcp/blob/main/docs/WIKI-FORMAT.md).

## Files

- An article is a `.md` file in UTF-8, in `WikiRoot` or any subfolder.
- Files and folders whose names start with a dot, such as `.obsidian`, are ignored.
- Shortcuts to other folders (symbolic links) are ignored too.

## Front matter

An article may start with a block of fields between two `---` lines:

```yaml
---
title: Anna of Greywater
summary: A smuggler who knows every channel of the delta.
tags: [character, delta]
---
```

| Field | In Scrivener |
| --- | --- |
| `title` | title of the document. Without it the file name is used. |
| `summary` | synopsis |
| `tags` | keywords |
| `scrivener` | the link to a document. The server writes it; don't edit it. |

Other fields are left alone.

## Links

| | `"WikiDialect": "markdown"` | `"WikiDialect": "wikilinks"` |
| --- | --- | --- |
| A link | `[the keep](../Places/Castle.md)` | `[[Castle]]` or `[[Castle\|the keep]]`; Markdown links work too |
| Where it points | a path relative to the article, or to the wiki folder when it starts with `/` | the name of an article in any folder |
| Tags | only in the front matter | also `#tag` in the text |

A link becomes a clickable link in Scrivener when the other article is in the project too. Otherwise you see it as typed. After you import more articles, ask Claude to pull from the wiki: it refreshes the links in the earlier ones.

`#tag` in the text is used for searching, but doesn't become a keyword.

## Formatting

| In the article | In Scrivener |
| --- | --- |
| paragraphs, lists, bold, italics, `http(s)` links | the same |
| headings | the heading styles of your project; a bold paragraph where there is no style for that level |
| `> quote` | the "Block Quote" style |
| `> [!note] Title` | a quote with a bold title |
| `- [ ]`, `- [x]` | an item with ☐ or ☑ |
| `~~text~~`, `==text==` | strikethrough, yellow highlight |
| a table with a `---` row below its header | a table with a bold header |
| code | the "Code Block" and "Code Span" styles |

Every line that isn't empty becomes a separate paragraph. Embedded notes, HTML and `[text][ref]` links stay in the document as typed.

When you push a change, unchanged paragraphs keep the article's own notation character for character. A changed paragraph gets the server's, for example `*italics*` instead of `_italics_`.

## Images

`![[map.png]]` and `![caption](Images/map.jpg)` show the image in Scrivener. `![[map.png|300]]` sets its width.

- PNG and JPEG files from the wiki folder work, up to 10 MB each. Anything else stays as text.
- Scrivener gets a copy. If you replace the file under the same name, ask Claude to pull the article with force.
- The server doesn't write image files. An image that you insert in Scrivener appears in the article only as `![image]`, and while it is there the article can't be pulled.

## Comments, footnotes and internal links

- Scrivener comments and footnotes appear in the article as Markdown footnotes. They don't come back as Scrivener footnotes.
- A Scrivener link to a document that isn't in the wiki appears as `[text](scrivlnk://…)`. It doesn't work outside Scrivener.
- Markdown has one kind of highlight, so a pull turns highlights of other colours yellow.
