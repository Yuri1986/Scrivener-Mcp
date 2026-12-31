# Security policy

## Supported versions

Only the newest stable release gets security fixes. Release candidates and developer builds are replaced by the next
build and are not patched.

## Reporting a vulnerability

Report a vulnerability privately through the repository's **Security** tab, "Report a vulnerability". Don't open a
public issue for it, and don't attach files from a real writing project: describe the steps on a made-up project.

A fix ships as a new release as soon as possible. The server updates itself only from this repository's Releases
(wiki, [Updating](https://github.com/Yuri1986/scrivener-mcp/wiki/Updating#what-is-checked)).

## What the server can touch

The server runs locally, opens no network connection by default, and writes only to the Scrivener project it was
pointed at (to the text of the manuscript only with `AllowManuscriptEdits=true`), to the wiki folder and to its own backup and log folders. A way around any of
these limits is a vulnerability.
