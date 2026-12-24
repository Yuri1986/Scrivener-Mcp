using System.ComponentModel;
using System.Globalization;
using System.Text;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using Scrivener.Core;
using Scrivener.Core.Configuration;
using Scrivener.Core.Model;
using Scrivener.Core.Project;
using Scrivener.Core.Text;
using Scrivener.Mcp.Hosting;

namespace Scrivener.Mcp.Tools;

/// <summary>Czytanie i przeszukiwanie tekstu.</summary>
[McpServerToolType]
public sealed class ReadingTools(ProjectSession session, IOptions<ServerOptions> options)
{
    private const string ScopeDescription =
        "all = cały projekt bez kosza (domyślnie), draft = manuskrypt, research = materiały, albo UUID, tytuł lub ścieżka folderu";

    [McpServerTool(Name = "read_document", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Treść jednego dokumentu jako Markdown, z przypisami i komentarzami.")]
    public string ReadDocument(
        [Description("UUID, tytuł albo ścieżka w binderze, np. Szkic/Rozdział 1/Scena 1")] string document,
        [Description("Dołącz synopsę")] bool includeSynopsis = false,
        [Description("Dołącz notatki")] bool includeNotes = false,
        [Description("Numer strony wyniku, od 1")] int page = 1) => session.Use(project =>
    {
        var text = new StringBuilder();
        AppendDocument(text, project, project.Find(document), "#", includeSynopsis, includeNotes);
        return Page(text, page);
    });

    [McpServerTool(Name = "read_folder", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Rozdział lub folder ze wszystkimi dokumentami, w kolejności bindera, jako Markdown.")]
    public string ReadFolder(
        [Description("UUID, tytuł albo ścieżka folderu")] string folder,
        [Description("Numer strony wyniku, od 1")] int page = 1) => session.Use(project =>
    {
        var text = new StringBuilder();
        Append(project.Find(folder), 1);
        return Page(text, page);

        void Append(BinderItem item, int level)
        {
            AppendDocument(text, project, item, new string('#', Math.Min(level, 6)), false, false);
            foreach (var child in item.Children)
            {
                Append(child, level + 1);
            }
        }
    });

    [McpServerTool(Name = "search", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Szuka dosłownego tekstu w tytułach, treści, synopsach, notatkach, komentarzach i przypisach. Zwraca akapity z lokalizacją.")]
    public string Search(
        [Description("Szukany tekst")] string query,
        [Description(ScopeDescription)] string scope = "all",
        [Description("Rozróżniaj wielkość liter")] bool caseSensitive = false,
        [Description("Ile akapitów kontekstu przed trafieniem i po nim")] int contextParagraphs = 0,
        [Description("Numer strony wyniku, od 1")] int page = 1) => session.Use(project =>
    {
        var needle = Required(query, nameof(query)).Normalize(NormalizationForm.FormC);
        var comparison = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var text = new StringBuilder();
        var hits = 0;
        foreach (var item in InScope(project, scope))
        {
            foreach (var (place, content) in Texts(project, item))
            {
                var paragraphs = content.Split('\n');
                var last = -1;
                for (var i = 0; i < paragraphs.Length; i++)
                {
                    if (!paragraphs[i].Normalize(NormalizationForm.FormC).Contains(needle, comparison))
                    {
                        continue;
                    }

                    hits++;
                    if (last < 0)
                    {
                        text.Append(CultureInfo.InvariantCulture, $"\n## {item.Path} — {place}\n`{item.Id}`\n");
                    }

                    var from = Math.Max(last + 1, i - Math.Max(0, contextParagraphs));
                    last = Math.Max(last, Math.Min(paragraphs.Length - 1, i + Math.Max(0, contextParagraphs)));
                    for (var line = from; line <= last; line++)
                    {
                        text.Append("> ").Append(paragraphs[line].Trim()).Append('\n');
                    }
                }
            }
        }

        return Page(text.Insert(0, $"Akapitów z „{query}”: {hits}\n"), page);
    });

    [McpServerTool(Name = "find_mentions", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Wszystkie zdania z danym terminem, do sprawdzania spójności postaci, miejsc i nazw. Obejmuje końcówki odmiany " +
        "(Borys → Borysem), ale nie zmianę tematu słowa (łódź → łodzi): wtedy podaj sam wspólny początek albo szukaj każdej formy osobno.")]
    public string FindMentions(
        [Description("Imię, nazwa albo początek słowa")] string term,
        [Description(ScopeDescription)] string scope = "all",
        [Description("Tylko dokładnie to słowo, bez końcówek")] bool wholeWord = false,
        [Description("Rozróżniaj wielkość liter")] bool caseSensitive = false,
        [Description("Numer strony wyniku, od 1")] int page = 1) => session.Use(project =>
    {
        var pattern = TextTools.MentionPattern(Required(term, nameof(term)), wholeWord, caseSensitive);
        var text = new StringBuilder();
        var hits = 0;
        foreach (var item in InScope(project, scope))
        {
            foreach (var (place, content) in Texts(project, item))
            {
                var sentences = TextTools.Sentences(content.Normalize(NormalizationForm.FormC)).Where(s => pattern.IsMatch(s)).ToList();
                if (sentences.Count > 0)
                {
                    hits += sentences.Count;
                    text.Append(CultureInfo.InvariantCulture, $"\n## {item.Path} — {place}\n`{item.Id}`\n").AppendJoin("", sentences.Select(s => $"- {s}\n"));
                }
            }
        }

        return Page(text.Insert(0, $"Zdań z „{term}”: {hits}\n"), page);
    });

    [McpServerTool(Name = "word_counts", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Liczba słów w dokumentach i suma. Liczy jak pasek pod edytorem Scrivenera; okno Statystyki daje nieco inne wartości.")]
    public string WordCounts(
        [Description(ScopeDescription)] string scope = "draft",
        [Description("Numer strony wyniku, od 1")] int page = 1) => session.Use(project =>
    {
        var counts = InScope(project, scope).Select(i => (Item: i, Words: project.CountWords(i))).ToList();
        var text = new StringBuilder($"Razem: {counts.Sum(c => c.Words)} słów");
        text.Append(CultureInfo.InvariantCulture, $" (z włączoną kompilacją: {counts.Where(c => c.Item.IncludeInCompile).Sum(c => c.Words)})\n\n");
        text.AppendJoin('\n', counts.Where(c => c.Words > 0).Select(c => $"- {c.Item.Path}: {c.Words}"));
        return Page(text, page);
    });

    internal static IEnumerable<BinderItem> InScope(ScrivenerProject project, string? scope) => scope?.Trim().ToUpperInvariant() switch
    {
        null or "" or "ALL" => project.Items(),
        "DRAFT" => project.Items().Where(i => i.IsInDraft),
        "RESEARCH" => project.Items().Where(i => i.Root.Type == BinderItemTypes.Research),
        _ => project.Find(scope).SelfAndDescendants(),
    };

    private static IEnumerable<(string Place, string Text)> Texts(ScrivenerProject project, BinderItem item)
    {
        yield return ("tytuł", item.Title);
        yield return ("treść", project.ReadContent(item).PlainText);
        yield return ("synopsa", project.ReadSynopsis(item));
        yield return ("notatki", project.ReadNotes(item).PlainText);
        foreach (var comment in project.ReadComments(item).Values)
        {
            yield return (comment.IsFootnote ? "przypis" : "komentarz", comment.Text);
        }
    }

    private static void AppendDocument(
        StringBuilder text, ScrivenerProject project, BinderItem item, string heading, bool includeSynopsis, bool includeNotes)
    {
        text.Append(CultureInfo.InvariantCulture, $"{heading} {item.Title}\n\n");
        Section("Synopsa", includeSynopsis ? project.ReadSynopsis(item) : "");
        // Otherwise a PDF or an image would look like an empty document.
        Section(null, item.HasReadableText ? "" : $"_{item.Type} file: this server does not read its content._");
        Section(null, project.ReadContent(item).ToMarkdown(project.ReadComments(item)));
        Section("Notatki", includeNotes ? project.ReadNotes(item).ToMarkdown() : "");

        void Section(string? title, string content)
        {
            if (content.Length > 0)
            {
                text.Append(title is null ? "" : $"**{title}:**\n\n").Append(content).Append("\n\n");
            }
        }
    }

    private static string Required(string value, string name) =>
        string.IsNullOrWhiteSpace(value) ? throw new ScrivenerException($"Parametr {name} nie może być pusty.") : value;

    private string Page(StringBuilder text, int page) => Paging.Page(text.ToString().TrimEnd(), page, options.Value.MaxResultChars);
}
