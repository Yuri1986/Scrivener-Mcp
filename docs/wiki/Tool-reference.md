You don't need these names to use the server: ask in your own words, and Claude chooses the tool. They help you to recognise what a permission prompt is about.

A document can be given by its title, its path in the binder or its UUID. Long results come in pages.

## Tools that only read

These work with the default settings, also while the project is open in Scrivener.

### Project

| Tool | What it does |
| --- | --- |
| `find_projects` | lists the projects in `ProjectRoots` |
| `open_project` | chooses the project to work on |
| `server_status` | version, current project, whether writing is allowed, recent changes |
| `project_overview` | structure with word counts, labels, statuses, synopses and first sentences |
| `get_binder` | the binder tree with titles, types and UUIDs, including the trash |
| `verify_integrity` | looks for missing or damaged files; repairs nothing |

### Text

| Tool | What it does |
| --- | --- |
| `read_document` | one document, with footnotes and comments, and on request the synopsis and notes |
| `read_folder` | a folder with all its documents |
| `search` | paragraphs with the exact text |
| `find_mentions` | sentences with a name, also with endings |
| `word_counts` | word counts, as below Scrivener's editor |

### Metadata and outline

| Tool | What it does |
| --- | --- |
| `get_metadata` | label, status, keywords, custom fields, dates and synopsis of a document |
| `list_metadata_definitions` | labels, statuses, keywords and custom fields that exist in the project |
| `query_by_metadata` | documents that meet all the given conditions |
| `export_outline` | the outline as a Markdown table or CSV |

### Snapshots

| Tool | What it does |
| --- | --- |
| `list_snapshots` | snapshots of a document or of the project |
| `read_snapshot` | the text of a snapshot |
| `compare_snapshot` | what has changed since a snapshot |

### Story wiki

These need `WikiRoot`.

| Tool | What it does |
| --- | --- |
| `wiki_list` | articles with their titles, tags and summaries |
| `wiki_read` | one article, exactly as in the file |
| `wiki_search` | lines with the exact text |
| `link_status` | which linked pairs are in sync, and which wait for a pull, a push or a decision |

## Tools that write

These need `"AllowWrites": true` and a project that is closed in Scrivener. `undo_last_change` takes back any of them.

### Synopses, notes and metadata

| Tool | What it does |
| --- | --- |
| `set_synopsis` | replaces the synopsis |
| `append_note` | adds a dated section at the end of the notes |
| `set_label`, `set_status` | sets an existing label or status |
| `add_keywords`, `remove_keywords` | adds or removes keywords on a document |
| `set_custom_metadata` | sets an existing custom field |

See [Synopses, notes and metadata](https://github.com/Yuri1986/scrivener-mcp/wiki/Synopses-notes-and-metadata).

### Pages and manuscript

| Tool | What it does |
| --- | --- |
| `create_page` | creates a page in "Claude Folder" |
| `update_page` | replaces the content of a page that Claude created |
| `edit_manuscript` | replaces one passage of the manuscript; also needs `"AllowManuscriptEdits": true` |
| `undo_last_change` | takes back the last change made by the server |

See [Pages from Claude](https://github.com/Yuri1986/scrivener-mcp/wiki/Pages-from-Claude), [Editing the manuscript](https://github.com/Yuri1986/scrivener-mcp/wiki/Editing-the-manuscript) and [Backups and undo](https://github.com/Yuri1986/scrivener-mcp/wiki/Backups-and-undo).

### Exchange with the story wiki

These need `WikiRoot` too.

| Tool | What it does |
| --- | --- |
| `import_from_wiki` | creates a document from an article and links them |
| `export_to_wiki` | creates a new article from a document outside the manuscript and links them |
| `unlink` | removes the link; the content stays on both sides |
| `pull_from_wiki` | updates the document from its article |
| `push_to_wiki` | updates the article from its document, after a preview |
| `resolve_differences` | lists the differences, then writes the versions you chose to both sides |

See [Story wiki](https://github.com/Yuri1986/scrivener-mcp/wiki/Story-wiki).

## Updating the server

| Tool | What it does |
| --- | --- |
| `install_update` | installs a newer version of the server; exists only with `"CheckForUpdates": true` |

See [Updating](https://github.com/Yuri1986/scrivener-mcp/wiki/Updating#through-claude).
