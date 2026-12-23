using System.ComponentModel;
using System.Globalization;
using System.Text;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using Scrivener.Core;
using Scrivener.Core.Configuration;
using Scrivener.Core.Model;
using Scrivener.Core.Project;
using Scrivener.Core.Rtf;
using Scrivener.Core.Text;
using Scrivener.Mcp.Hosting;

namespace Scrivener.Mcp.Tools;

/// <summary>Snapshoty dokumentów i kontrola spójności projektu.</summary>
[McpServerToolType]
public sealed class SnapshotTools(ProjectSession session, ProjectAccess access, IOptions<ServerOptions> options)
{
    private const string SnapshotIdDescription = "Identyfikator snapshotu z list_snapshots";

    [McpServerTool(Name = "list_snapshots", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Snapshoty jednego dokumentu albo całego projektu, od najstarszego: identyfikator, data, tytuł i liczba słów.")]
    public string ListSnapshots(
        [Description("UUID, tytuł albo ścieżka dokumentu; puste = cały projekt")] string? document = null,
        [Description("Numer strony wyniku, od 1")] int page = 1) => session.Use(project =>
    {
        var items = project.Items(includeTrash: true).ToLookup(i => i.Id, StringComparer.OrdinalIgnoreCase);
        var text = new StringBuilder();
        var count = 0;
        foreach (var id in string.IsNullOrWhiteSpace(document) ? project.SnapshotDocumentIds() : [project.Find(document).Id])
        {
            text.Append(CultureInfo.InvariantCulture, $"\n## {items[id].FirstOrDefault()?.Path ?? "(dokumentu nie ma już w binderze)"}\n");
            try
            {
                foreach (var snapshot in project.Snapshots(id))
                {
                    count++;
                    text.Append(CultureInfo.InvariantCulture, $"- `{snapshot.Id}` {snapshot.Title ?? "(bez wpisu w indeksie)"} — ")
                        .Append(snapshot.HasFile
                            ? $"{TextTools.CountWords(project.ReadSnapshot(snapshot).PlainText)} słów\n"
                            : "brak pliku z treścią\n");
                }
            }
            catch (ScrivenerException e)
            {
                // Jeden uszkodzony plik nie może ukryć snapshotów pozostałych dokumentów.
                text.Append("- ").Append(e.Message).Append('\n');
            }
        }

        return Page(text.Insert(0, $"Snapshotów: {count}\n"), page);
    });

    [McpServerTool(Name = "read_snapshot", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Treść snapshotu jako Markdown, z przypisami i komentarzami z tamtej chwili.")]
    public string ReadSnapshot(
        [Description(SnapshotIdDescription)] string snapshotId,
        [Description("Numer strony wyniku, od 1")] int page = 1) => session.Use(project =>
    {
        var snapshot = project.FindSnapshot(snapshotId);
        var content = project.ReadSnapshot(snapshot).ToMarkdown(project.ReadSnapshotComments(snapshot));
        return Page(new StringBuilder($"# {snapshot.Title ?? snapshot.Stamp}\n\n{content}"), page);
    });

    [McpServerTool(Name = "compare_snapshot", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Co zmieniło się w dokumencie od snapshotu. Porównuje tekst, przypisy i komentarze, bez formatowania. " +
        "Wiersze: „- ” usunięty akapit, „+ ” dodany, „~ ” zmieniony, a w nim [-usunięte-] i {+dodane+}; ¶ to granica akapitu.")]
    public string CompareSnapshot(
        [Description(SnapshotIdDescription)] string snapshotId,
        [Description("Numer strony wyniku, od 1")] int page = 1) => session.Use(project =>
    {
        var snapshot = project.FindSnapshot(snapshotId);
        var item = project.Items(includeTrash: true).FirstOrDefault(i => string.Equals(i.Id, snapshot.DocumentId, StringComparison.OrdinalIgnoreCase))
            ?? throw new ScrivenerException("Dokumentu z tego snapshotu nie ma już w binderze, więc nie ma z czym porównać. Treść pokaże read_snapshot.");
        var before = project.ReadSnapshot(snapshot);
        var after = project.ReadContent(item);
        var difference = TextDiff.Render(
            WithComments(before, project.ReadSnapshotComments(snapshot)), WithComments(after, project.ReadComments(item)));
        return Page(new StringBuilder(
            $"# {item.Path}\n\nSnapshot „{snapshot.Title ?? snapshot.Stamp}” → bieżąca wersja. " +
            $"Słów: {TextTools.CountWords(before.PlainText)} → {TextTools.CountWords(after.PlainText)}.\n\n" +
            (difference.Length > 0 ? difference : "Tekst jest identyczny. Formatowanie nie było porównywane.")), page);
    });

    [McpServerTool(Name = "verify_integrity", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Szuka uszkodzeń projektu: brakujące lub powtórzone UUID, brakujące i nieczytelne pliki, osierocone katalogi danych i snapshotów. " +
        "Niczego nie naprawia.")]
    public string VerifyIntegrity([Description("Numer strony wyniku, od 1")] int page = 1) => session.Use(project =>
    {
        var problems = IntegrityCheck.Run(project);
        var text = new StringBuilder();
        if (access.GetOpenState(project.DirectoryPath) is OpenState.Open or OpenState.Locked)
        {
            text.Append("Projekt jest otwarty w Scrivenerze, więc część uwag może wynikać z trwającego zapisu. Miarodajny jest wynik po zamknięciu.\n\n");
        }

        text.Append(CultureInfo.InvariantCulture,
            $"Sprawdzono elementów: {project.Items(includeTrash: true).Count()}. Błędów: {Of(ProblemSeverity.Error).Count()}, uwag: {Of(ProblemSeverity.Warning).Count()}.\n");
        Append("Błędy", ProblemSeverity.Error);
        Append("Uwagi", ProblemSeverity.Warning);
        return Page(text, page);

        IEnumerable<IntegrityProblem> Of(ProblemSeverity severity) => problems.Where(p => p.Severity == severity);

        void Append(string title, ProblemSeverity severity)
        {
            if (Of(severity).Any())
            {
                text.Append(CultureInfo.InvariantCulture, $"\n## {title}\n").AppendJoin("", Of(severity).Select(p => $"- {p.Message}\n"));
            }
        }
    });

    private static string WithComments(RtfDocument content, IReadOnlyDictionary<string, DocumentComment> comments) => string.Join(
        '\n', comments.Values.Select(c => $"[{(c.IsFootnote ? "przypis" : "komentarz")}] {c.Text}").Prepend(content.PlainText));

    private string Page(StringBuilder text, int page) => Paging.Page(text.ToString().TrimEnd(), page, options.Value.MaxResultChars);
}
