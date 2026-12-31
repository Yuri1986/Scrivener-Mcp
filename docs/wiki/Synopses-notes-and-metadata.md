Claude can fill in what surrounds the text: synopses, notes, labels, statuses, keywords and custom fields. This works for documents in the manuscript too, because it doesn't touch their text.

## Allowing Claude to write

1. Set `"AllowWrites": true` in [appsettings.json](https://github.com/Yuri1986/scrivener-mcp/wiki/Settings) and restart Claude Desktop.
2. Close the project in Scrivener every time you want Claude to write. Reading works with the project open, writing doesn't.

Every change is backed up first, and you can take it back: "Undo the last change". See [Backups and undo](https://github.com/Yuri1986/scrivener-mcp/wiki/Backups-and-undo).

## What can be changed

| What | How it works |
| --- | --- |
| Synopsis | The new text **replaces** the old one. An empty text removes it. |
| Notes | A new section with the date and an optional heading is **added at the end**. Your existing notes are never changed. |
| Label, status | Set to one that already exists in the project, or removed. |
| Keywords | Added or removed on a document. A new keyword is created in the project when it doesn't exist yet. |
| Custom fields | Set or cleared. The field must exist. |

Claude can't create labels, statuses or custom fields. Add them in Scrivener first. The one exception is the field `WikiPath`, which the server creates for a [story wiki](https://github.com/Yuri1986/scrivener-mcp/wiki/Story-wiki).

### Values of custom fields

| Type of field | What to give |
| --- | --- |
| Text | one line of text |
| List | one of the options defined in Scrivener |
| Date | a date such as `2027-03-15` |
| Checkbox | yes or no |

## Examples

> Write a synopsis of one or two sentences for each scene in chapter 4 that has none.

> Add a note to scene 7: check how long the ride from the castle takes. Heading: "To do".

> Read chapter 1 and add the names of the characters present in each scene as keywords. Show me the list before you write anything.

Ask to see a proposal first when Claude is about to change many documents. Each document is a separate change, so undoing twenty synopses takes twenty steps.

## After a change

Scrivener's corkboard and search show the new state as soon as you open the project. If a changed document is linked to a [story wiki](https://github.com/Yuri1986/scrivener-mcp/wiki/Story-wiki), Claude reminds you that the article has the old version.
