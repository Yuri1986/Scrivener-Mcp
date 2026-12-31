# Manual test on Windows

CI checks the code on Windows, but it has neither Scrivener nor Claude Desktop. These steps check the rest.
If something does not match, the step number, the result and the last lines of the log
from `%LOCALAPPDATA%\ScrivenerMcp\logs` are enough. The log may contain paths and titles from the project: remove them before pasting.

The prompts are examples; you can ask in any language. Titles such as "Scena 1" come from the test project, which is in Polish.

## Stage 2: read only

Use the test project copied from `tests/fixtures/Przykład Testowy.scriv` to `C:\Writing\Test\`.

1. Download the newest release (`ScrivenerMcp-<version>-win-x64.zip`) or the `ScrivenerMcp-win-x64` artifact of the last CI run on `main` and extract it to `C:\Tools\ScrivenerMcp\`.
2. Copy `appsettings.example.json` as `appsettings.json` and set `"ProjectRoots": [ "C:\\Writing\\Test" ]`.
3. Add the server to the Claude Desktop configuration (wiki, [Installation](https://github.com/Yuri1986/scrivener-mcp/wiki/Installation#step-3-connect-it-to-claude-desktop)) and restart Claude Desktop.
   Expected: the `scrivener` server has 39 tools, 17 of which write.
4. Scrivener closed. Ask: "What is the status of the Scrivener server and which projects do you see?".
   Expected: one project, status "closed", no warnings.
5. "Show the project overview and the word count of the draft". Expected: 119 words in total, 107 without Scena 3a.
6. "Read Scena 1". Expected: correct Polish characters, italics, bold, a footnote at the end.
7. "Find all mentions of Borys". Expected: sentences from the scene, the synopsis and the notes.
8. Open the project in Scrivener and repeat step 4. Expected: the status says it is open in Scrivener.
9. Without closing the project, add one sentence to Scena 4, wait 5 seconds and ask to read Scena 4.
   Expected: the new sentence is visible, and Scrivener reports no save error.
10. Ask to open a project outside `ProjectRoots`. Expected: a refusal.

Only then add the folder with a real project to `ProjectRoots` and check:

11. Whether `project_overview` shows the whole structure and takes an acceptable time.
12. Whether the text of a few scenes looks right, especially lists, headings, quotes and tables. The test project has none.

## Stage 4: writing synopses and metadata

Only on a copy of the test project. Set `"AllowWrites": true` and restart Claude Desktop. Scrivener closed.

1. Ask for these changes in Scena 2, one after another: a two-line synopsis with Polish characters, a note "sprawdzić mapę" with the heading "Do zrobienia",
   the label "POV: Borys", the status "Gotowe", a new keyword "test ż", the field "Pora dnia" = "zmierzch".
2. Also append a note to Scena 3a, which had no notes so far.
3. Open the project in Scrivener. Expected: no message about recovery or damage.
4. In Scena 2 check the synopsis (on the corkboard too), notes, label, status, keyword and custom field. The earlier notes must
   keep their formatting. Check the note in Scena 3a.
5. Check that the content of the scenes and the order in the binder have not changed.
6. With the project open, ask to change a synopsis. Expected: a refusal.
7. Add something to Scena 2, close Scrivener normally and open it again. The changes from step 1 must remain.
8. Close Scrivener, ask for a new synopsis of Scena 4 and then to undo the last change. Open the project. Expected: the previous synopsis.

## Stage 5: pages

Only on a copy of the test project, with `"AllowWrites": true` and Scrivener closed.

1. Ask: "Create a page 'Postać: Żaneta' in Scrivener in the subfolder 'Postacie': headings 1 and 2, a paragraph with bold, italics and a link,
   a bulleted list with a nested one, a numbered list, a quote".
2. Open the project. Expected: no messages, "Claude Folder" before the trash, with "Postacie" and the page in it.
3. Check the formatting: the font as in the rest of the project, the styles "Heading 1", "Heading 2" and "Block Quote" recognised in the style list,
   correct Polish characters.
4. In both lists add an item with the Enter key. Expected: the next bullet and the next number. Check the indentation of the nested list.
5. Search the project for a word that is only on the new page.
   Then close Scrivener, ask for a new synopsis of Scena 1 and open Rozdział 1 on the corkboard.
   Expected: the card shows the new synopsis right away, without clicking.
6. Add a sentence to the page, close Scrivener and ask to replace the content of the page. Expected: a refusal that mentions the author's changes.
7. Agree to overwrite. Open the project and check the new content, then do a trial compile of the manuscript: the page must not appear in it.
8. Close Scrivener, ask to create a second page and then to undo the last change. Open the project. Expected: the second page is gone.

## Stage 6: snapshots and integrity check

Read only, so `AllowWrites` does not matter. Steps 1–4 on a copy of the test project.

1. In Scrivener take a snapshot of Scena 2 with the title "Before the change". Then change one word in it, add a paragraph and delete one sentence.
2. Wait 5 seconds and ask: "Show the snapshots of Scena 2 and compare 'Before the change' with the current version".
   Expected: exactly the three changes from step 1 and nothing else.
3. Compare the result with the comparison in Scrivener's snapshot panel (*Compare*).
4. Close Scrivener and ask to check the integrity of the project. Expected: 0 errors. Report remarks about checksums or missing
   directories if only Scrivener and the server have changed the project.
5. Ask to check the integrity of a real project. The server changes nothing in it. Expected: 0 errors and an acceptable time.
   The result contains titles and UUIDs, so remove them before pasting it into an issue.

## Stage 7, part 1: reading the wiki

1. Copy `tests/fixtures/wiki/wikilinks` to `C:\Writing\TestWiki`. In `appsettings.json` set `"WikiRoot": "C:\\Writing\\TestWiki"`
   and `"WikiDialect": "wikilinks"`. Restart Claude Desktop.
2. "Which articles are in the wiki?". Expected: 4 articles, three tags at "Postacie/Ala.md".
3. "Read the article about Ala from the wiki". Expected: literal content, and one non-existent article in the list of links.
4. Point `WikiRoot` at a real wiki and choose the dialect. Check the number of articles and the links in a few of them. The server writes nothing there.

## Stage 7, part 2: import and export

On a copy of the test project and the copy of the wiki from part 1, with `"AllowWrites": true` and Scrivener closed.

1. "Import the article about Ala from the wiki into the subfolder Postacie". Open the project. Expected: no messages, a document
   "Wiki/Postacie/Ala" with formatting, the keyword "postać", and in the custom metadata the field `WikiPath` = `Postacie/Ala.md`.
2. In Scrivener change any custom field of this document, close the project and open it again. Expected: `WikiPath` remains.
3. Open `Postacie/Ala.md` in the wiki program. Expected: only the `scrivener:` block was added, and the program reports no error.
4. Close Scrivener. "Export the document 'Miejsce: Gród Żmijowy' to the wiki as Miejsca/Gród nowy". Check the article.
5. Ask to export Scena 1. Expected: a refusal.
6. Undo the last change. Expected: the article from step 4 disappears, and the document loses `WikiPath`.

## Stage 7, part 3: synchronization

After the import from part 2 (step 1). Close Scrivener before every request that writes.

1. "What is the state of the wiki links?". Expected: the document is in sync, also after opening and closing it in Scrivener without changes.
2. Change a sentence in the article in the wiki program and ask to pull the changes. Expected: the new sentence is visible in Scrivener.
3. Change one word in Scrivener and ask to push it to the wiki. Expected: first a preview with that word, and a write after you agree.
   In the article file only that paragraph and the `scrivener:` block have changed.
4. Change the same paragraph differently on both sides and ask to pull from the wiki. Expected: a conflict, both sides unchanged,
   no new files in the wiki. Change a second paragraph in Scrivener only and a third in the wiki only, and ask to settle the differences.
   Expected: Claude lists three numbered differences with both versions and asks about each one. Choose different sides.
   Expected: both sides have the same text with your choices, and `undo_last_change` restores both sides.
5. Change something in the article and, in a new conversation, ask about the server status. Expected: Claude itself says that there is a change to pull from the wiki.
6. Ask for a new synopsis of the linked document. Expected: Claude reminds you about the wiki and offers to push it.
7. Do a trial compile of the manuscript. Expected: it contains no documents from the "Wiki" folder.

## Stage 7, part 4: look of the articles

On a copy of the test project and of the `wikilinks` wiki, with Scrivener closed for every write.

1. "Import the articles about Borys and Gród Żmijowy". Expected: Claude says that "Ala" can be refreshed.
2. "Refresh the documents from the wiki". Open "Ala". Expected: clickable "Borys", "grodu" and "Gród Żmijowy", and `[[Nieistniejący]]` as text;
   "Callout" in bold in a quote; the code block in the Consolas font, without the fence.
3. Click the link "grodu". Expected: Scrivener opens "Gród Żmijowy".
4. Change one word in a paragraph with links and one in the code block, close the project and ask for a preview of the changes for the wiki.
   Expected: only those two words; in the preview the links have the `[[…]]` syntax, and the code has the language `dataview`.
5. In the wiki, add a table to any linked article and pull the change:
   `| Kto | Gdzie |`, `| --- | --- |`, `| [[Borys]] | [[Gród Żmijowy\|gród]] |`. Expected: a table with clickable links in the cells.
6. In Scrivener change one word in another paragraph of these documents and close the project. Expected: the push preview shows only that word.
7. In the wiki, add the paragraph `Was ~~struck out~~ and ==highlighted==.` to a linked article and pull the change. Expected: strikethrough and a yellow
   background, without the characters. Then strike out another word in Scrivener and close the project. Expected: the push preview shows that word in `~~…~~`.

## Stage 7, part 5: images

On the same copy of the project and the wiki, with Scrivener closed for every write.

1. Copy any PNG file into the wiki as `map.png` and a JPEG as `portrait.jpg`. In "Ala" add a separate paragraph `![[map.png|300]]`
   and the sentence "Her portrait ![[portrait.jpg]] hangs here.".
2. "Pull the changes from the wiki". Open "Ala". Expected: both images visible, the map about 300 pixels wide.
3. Change one word in the sentence with the portrait and close the project. "Show what will change in the wiki". Expected: only that word;
   the notation `![[portrait.jpg]]` unchanged.
4. Open "Ala" once more. Expected: after Scrivener has saved it, both images are still visible.
5. Insert an image of your own in another paragraph and close the project. "Pull Ala from the wiki with force". Expected: a refusal because of the inserted image.

## Stage 8: editing the manuscript

Only on a copy of the test project, with `"AllowWrites": true` and Scrivener closed for every write.

1. Without `AllowManuscriptEdits` in `appsettings.json` ask: "In Scena 1 change 'łodzią' to 'tratwą'". Expected: a refusal that names the setting.
2. Set `"AllowManuscriptEdits": true`, restart Claude Desktop and repeat. Open the project. Expected: no messages, "tratwą" in bold like the word before it,
   and the italics, the underlined word, the link "Gród" and the footnote as they were.
3. Close Scrivener. "In Scena 3 add a paragraph 'Nowy akapit.' before 'Akapit z wcięciem'". Open the project.
   Expected: a separate paragraph with the same font and first line indent. Click at its end and press Enter: the next paragraph looks the same.
4. Add a word to that paragraph in Scrivener, close and open the project. Expected: everything is still there. Search the project for "akapit": the scene is found.
5. In Scrivener put a comment on one word, an image and a list into Scena 2, and close the project. Ask to change one word next to the comment, one in the list and one
   in the paragraph with the image. Expected: the comment, the image and the list are unchanged.
6. Ask to delete the commented word. Expected: a refusal.
7. Close Scrivener, ask to change a sentence and then to undo the last change. Expected: the previous sentence.
8. Ask to change a word in "Miejsce: Gród Żmijowy" (Research). Expected: a refusal.

## Updating the server

You need two releases that have the `update` command; below, `A` is the older and `B` the newer one. Use a separate folder, e.g. `C:\Tools\ScrivenerMcpTest`,
with its own `appsettings.json`. For `dev` versions set `"UpdateChannel": "dev"`.

1. Extract `A` and run `.\ScrivenerMcp.exe update --check` in a terminal. Expected: the number of `B`, nothing changes.
2. Point the Claude Desktop configuration at this exe, set `"CheckForUpdates": true` and restart Claude Desktop.
   Ask about the server status. Expected: Claude mentions `B` and asks for consent, and installs nothing.
3. Agree. Expected: a permission prompt for `install_update` with the number of `B`, then information about a restart.
4. Without a restart ask for the project overview and the list of wiki articles. Expected: the server keeps working.
5. Quit Claude Desktop completely and start it again. Expected: `server_status` shows `B`, the settings are unchanged.
6. Run `.\ScrivenerMcp.exe rollback` and restart Claude Desktop. Expected: `A` is running, and Claude does not offer `B` again.
7. Set `"CheckForUpdates": false` and restart. Expected: there is no `install_update` tool, and `update --check` works in the terminal.
