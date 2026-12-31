Everything on this page only reads. It works with the default settings and also while the project is open in Scrivener.

## The structure of the project

- **Overview:** the structure with the word count, label, status, synopsis and first sentence of each document, without the trash. A good start for every new conversation.
- **Binder:** titles and types only, for the whole project or one folder. It shows the trash too.

> Show the overview of my project.

## Reading text

Claude can read one document, or a folder with everything in it, in binder order. The text comes with its bold, italics, lists, tables, footnotes and comments. For a single document you can ask for the synopsis and notes too.

> Read chapter 2 and list the open questions a reader would have at its end.

PDF files, images and other media are listed, but their content is not read.

## Searching for text

A search finds the exact text you give, in titles, content, synopses, notes, comments and footnotes. It returns whole paragraphs and says where each one is. You can narrow it:

- to the manuscript, to the Research folder or to any folder;
- to the same upper and lower case;
- or widen it by a few paragraphs around each match.

> Search the manuscript for "silver key", with one paragraph of context.

The trash is not searched.

## Mentions of a character or place

For names there is a separate search. It returns every sentence with the name and also finds the name with an ending: "Borys" finds "Borysem" and "Borys's".

> Find every mention of Borys and check whether his eye colour is consistent.

Two things to know:

- It finds words that **begin** with what you gave. "Ann" also finds "Anna" and "announced". Ask for the whole word only, or for matching case, when that gets in the way.
- It doesn't find forms in which the beginning itself changes, such as "wife" and "wives", or "łódź" and "łodzi". Ask for each form, or for the part they share.

It doesn't know who "she" is. Claude has to read the text for that.

## Word counts

The numbers match the counter below Scrivener's editor. The Statistics window in Scrivener gives slightly different values. The total also says how many of the words are included in compile.

> How long is each chapter of the manuscript?

## Metadata

Claude can show the label, status, keywords, custom fields, dates and synopsis of a document, list what is defined in the project, and find documents that meet several conditions at once.

> List all scenes with the label "POV: Anna" and the status "First draft".

A label or status that doesn't exist is reported as an error with the available names, so a typo doesn't look like "no results".

## Outline

The outline is a table with the path, type, word count, label, status, keywords, inclusion in compile, custom fields and synopsis of each document. It can be a Markdown table or CSV for a spreadsheet.

> Export the outline of the manuscript as CSV.

Claude gives it to you in the conversation. The server doesn't save a file.

## Snapshots

Claude can list the snapshots of a document or of the whole project, read one, and compare it with the current text word by word.

> What did I change in scene 5 since the snapshot "Before the edit"?

The comparison covers the text, footnotes and comments. It doesn't show changes of formatting. The server can't take, restore or delete snapshots.

## Checking the project for damage

> Check the integrity of my project.

The check looks for missing and unreadable files, duplicate identifiers, and folders and snapshots left over from documents that no longer exist. It repairs nothing. For the most reliable result, close the project in Scrivener first.

- **An error** means that something is missing or damaged. Restore it from a backup, or open the project in Scrivener and look at the documents it names.
- **A warning** is often harmless. For example, a checksum that differs means that another program, or a synchronized folder, changed a file.
