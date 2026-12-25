using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.E2E.Server.WhenCallingReadTools;

public sealed class ForProjectFromScrivener : ServerTestBase
{
    [Theory]
    [InlineData("project_overview", null, null, "Synopsis: Ala wypływa z przystani")]
    [InlineData("get_binder", null, null, "Do usunięcia [Text]")]
    [InlineData("read_document", "document", "Scena 1: Żółta łódź", "**łodzią**")]
    [InlineData("read_document", "document", "E698DD3D-5DD5-46B0-A76D-AF39BFE4EEB7", "_Image file: this server does not read its content._")]
    [InlineData("read_folder", "folder", "Rozdział 2 - Środek", "Wspomnienie z dzieciństwa")]
    [InlineData("search", "query", "PRZYPIS ĄĘ", "Paragraphs with “PRZYPIS ĄĘ”: 1")]
    [InlineData("search", "query", "macierzanka", "— notes")]
    [InlineData("find_mentions", "term", "Borys", "konfliktu z Borysem")]
    [InlineData("get_metadata", "document", "Scena 1: Żółta łódź", "żeglarstwo")]
    [InlineData("list_metadata_definitions", null, null, "zmierzch")]
    [InlineData("query_by_metadata", "keyword", "łódź ćma", "Scena 3a: Wspomnienie")]
    [InlineData("export_outline", "format", "csv", "Scena 3a: Wspomnienie\",\"Text\",\"12\"")]
    [InlineData("export_outline", "format", "markdown", "| --- |")]
    [InlineData("list_snapshots", null, null, "/2026-12-21-22-22-05+0100` Wersja ąę 1 — ")]
    [InlineData("list_snapshots", "document", "Scena 2: Łąka nad Wisłoką", "Snapshots: 1")]
    [InlineData("read_snapshot", "snapshotId", TestProject.Scene1 + "/2026-12-21-22-22-05+0100", "Przypis ąę: zmyślony.")]
    [InlineData("compare_snapshot", "snapshotId", TestProject.Scene1 + "/2026-12-21-22-22-25+0100", "The text is identical")]
    [InlineData("compare_snapshot", "snapshotId", TestProject.Scene1 + "/2026-12-21-22-22-05+0100", "Snapshot “Wersja ąę 1” → current version")]
    [InlineData("wiki_list", "tag", "rzeka", "Articles: 1\n\n- Postacie/Ala.md — Ala; tags: postać, rzeka/przewoźnicy, żółty")]
    [InlineData("wiki_list", "folder", "Archiwum", "- Archiwum/Stare/Borys.md — Borys")]
    [InlineData("wiki_read", "path", "Postacie/Ala", "Links: Postacie/Borys.md; Miejsca/Gród Żmijowy.md; Nieistniejący (no such article)")]
    [InlineData("wiki_search", "query", "callout", "Matches for “callout”: 2")]
    [InlineData("link_status", null, null, "Links: 0")]
    [InlineData("verify_integrity", null, null, "Errors: 0")]
    [InlineData("word_counts", null, null, "Total: 119 words (included in compile: 107)")]
    public async Task ReturnsItsContent(string tool, string? name, string? value, string expected)
    {
        var (text, isError) = await Call(tool, name is null ? null : new() { [name] = value });

        Assert.False(isError, text);
        Assert.Contains(expected, text, StringComparison.Ordinal);
    }
}