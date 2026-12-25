using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.E2E.Server.WhenCallingReadTools;

public sealed class ForProjectFromScrivener : ServerTestBase
{
    [Test]
    [Arguments("project_overview", null, null, "Synopsis: Ala wypływa z przystani")]
    [Arguments("get_binder", null, null, "Do usunięcia [Text]")]
    [Arguments("read_document", "document", "Scena 1: Żółta łódź", "**łodzią**")]
    [Arguments("read_document", "document", "E698DD3D-5DD5-46B0-A76D-AF39BFE4EEB7", "_Image file: this server does not read its content._")]
    [Arguments("read_folder", "folder", "Rozdział 2 - Środek", "Wspomnienie z dzieciństwa")]
    [Arguments("search", "query", "PRZYPIS ĄĘ", "Paragraphs with “PRZYPIS ĄĘ”: 1")]
    [Arguments("search", "query", "macierzanka", "— notes")]
    [Arguments("find_mentions", "term", "Borys", "konfliktu z Borysem")]
    [Arguments("get_metadata", "document", "Scena 1: Żółta łódź", "żeglarstwo")]
    [Arguments("list_metadata_definitions", null, null, "zmierzch")]
    [Arguments("query_by_metadata", "keyword", "łódź ćma", "Scena 3a: Wspomnienie")]
    [Arguments("export_outline", "format", "csv", "Scena 3a: Wspomnienie\",\"Text\",\"12\"")]
    [Arguments("export_outline", "format", "markdown", "| --- |")]
    [Arguments("list_snapshots", null, null, "/2026-12-21-22-22-05+0100` Wersja ąę 1 — ")]
    [Arguments("list_snapshots", "document", "Scena 2: Łąka nad Wisłoką", "Snapshots: 1")]
    [Arguments("read_snapshot", "snapshotId", TestProject.Scene1 + "/2026-12-21-22-22-05+0100", "Przypis ąę: zmyślony.")]
    [Arguments("compare_snapshot", "snapshotId", TestProject.Scene1 + "/2026-12-21-22-22-25+0100", "The text is identical")]
    [Arguments("compare_snapshot", "snapshotId", TestProject.Scene1 + "/2026-12-21-22-22-05+0100", "Snapshot “Wersja ąę 1” → current version")]
    [Arguments("wiki_list", "tag", "rzeka", "Articles: 1\n\n- Postacie/Ala.md — Ala; tags: postać, rzeka/przewoźnicy, żółty")]
    [Arguments("wiki_list", "folder", "Archiwum", "- Archiwum/Stare/Borys.md — Borys")]
    [Arguments("wiki_read", "path", "Postacie/Ala", "Links: Postacie/Borys.md; Miejsca/Gród Żmijowy.md; Nieistniejący (no such article)")]
    [Arguments("wiki_search", "query", "callout", "Matches for “callout”: 2")]
    [Arguments("link_status", null, null, "Links: 0")]
    [Arguments("verify_integrity", null, null, "Errors: 0")]
    [Arguments("word_counts", null, null, "Total: 119 words (included in compile: 107)")]
    public async Task ReturnsItsContent(string tool, string? name, string? value, string expected)
    {
        var (text, isError) = await Call(tool, name is null ? null : new() { [name] = value });

        await Assert.That(isError).IsFalse().Because(text);
        await Assert.That(text).Contains(expected);
    }
}