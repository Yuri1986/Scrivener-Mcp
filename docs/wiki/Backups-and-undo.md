Keep your own backups of your projects. The server backs up each file before it changes it, but that doesn't replace a backup of the whole project.

## What happens during a change

1. The server checks that writing is allowed and that the project is closed in Scrivener.
2. It copies the files it is about to change.
3. It writes the change and checks the result.
4. It adds an entry to a journal of changes.

If any step fails, it puts the files back as they were and tells you.

## Undoing a change

> Undo the last change.

This takes back the last change that the server made. Ask again to take back the one before it. The project must be closed in Scrivener, and `AllowWrites` must be on. Undoing an edit of the manuscript also needs `AllowManuscriptEdits`.

Undo doesn't touch what you did yourself in Scrivener. If you have edited the same document since the server's change, it refuses, because it would erase your newer version. The message then gives the backup folder with the earlier version.

A change that also wrote to your [story wiki](https://github.com/Yuri1986/scrivener-mcp/wiki/Story-wiki) is undone on both sides.

## Where the backups are

They are in the folder from the setting [BackupDirectory](https://github.com/Yuri1986/scrivener-mcp/wiki/Settings#choosing-the-backup-folder), by default `%LOCALAPPDATA%\ScrivenerMcp\backups`. Each project has its own folder there, with a copy of the files before each change and the journal `changelog.jsonl`.

- They contain text from your project. Treat them like the project itself.
- The server never deletes them, so the folder grows. If you delete old backups, you can't undo those changes any more. Don't delete `changelog.jsonl`: undo and the exchange with a story wiki need it.

## If a write was interrupted

If the computer or Claude Desktop stops in the middle of a write, the project may hold a part of the change. Claude tells you so when it opens the project. **Don't edit the project in Scrivener then.** Ask Claude for any small change, such as a note: before writing it, the server first puts the project back to the state from before the interrupted change.

If the server says instead that **the record of an unfinished change cannot be read**, it stops writing until you decide:

1. The message names a file `pending.json` in a backup folder. The other files in that folder are the versions from before the change.
2. Compare them with the project. If something is wrong in the project, copy the project somewhere safe and restore the files from the backup.
3. Delete that `pending.json`. Writing works again.
