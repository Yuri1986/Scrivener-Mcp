using System.Globalization;
using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Text.Models;
using Scrivener.Core.Text.Services;

namespace Scrivener.Core.Project.Services;

/// <summary>Searches titles, content, synopses, notes, comments and footnotes.</summary>
public sealed class ProjectSearch
{
    private readonly TextStatistics _statistics;

    public ProjectSearch(TextStatistics statistics)
    {
        ArgumentNullException.ThrowIfNull(statistics);

        _statistics = statistics;
    }

    /// <summary>The paragraphs with a literal text, with their location.</summary>
    /// <param name="project">Project.</param>
    /// <param name="query">Text to search for.</param>
    /// <param name="scope">Where to search; see <see cref="ScrivenerProject.ItemsIn"/>.</param>
    /// <param name="comparison">How letters are compared.</param>
    /// <param name="contextParagraphs">How many paragraphs to show before and after a match.</param>
    public string Paragraphs(ScrivenerProject project, string query, string? scope, StringComparison comparison, int contextParagraphs)
    {
        ArgumentNullException.ThrowIfNull(project);

        var needle = Required(query, nameof(query)).Normalize(NormalizationForm.FormC);
        var text = new StringBuilder();
        var hits = 0;
        foreach (var item in project.ItemsIn(scope))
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

        return text.Insert(0, $"Paragraphs with “{query}”: {hits}\n").ToString();
    }

    /// <summary>The sentences with a term, covering its inflected endings.</summary>
    public string Mentions(ScrivenerProject project, string term, string? scope, MentionOptions options)
    {
        ArgumentNullException.ThrowIfNull(project);

        var pattern = _statistics.MentionPattern(Required(term, nameof(term)), options);
        var text = new StringBuilder();
        var hits = 0;
        foreach (var item in project.ItemsIn(scope))
        {
            foreach (var (place, content) in Texts(project, item))
            {
                var sentences = _statistics.Sentences(content.Normalize(NormalizationForm.FormC)).Where(s => pattern.IsMatch(s)).ToList();
                if (sentences.Count > 0)
                {
                    hits += sentences.Count;
                    text.Append(CultureInfo.InvariantCulture, $"\n## {item.Path} — {place}\n`{item.Id}`\n").AppendJoin("", sentences.Select(s => $"- {s}\n"));
                }
            }
        }

        return text.Insert(0, $"Sentences with “{term}”: {hits}\n").ToString();
    }

    private static IEnumerable<(string Place, string Text)> Texts(ScrivenerProject project, BinderItem item)
    {
        yield return ("title", item.Title);
        yield return ("content", project.ReadContent(item).PlainText);
        yield return ("synopsis", project.ReadSynopsis(item));
        yield return ("notes", project.ReadNotes(item).PlainText);
        foreach (var comment in project.ReadComments(item).Values)
        {
            yield return (comment.IsFootnote ? "footnote" : "comment", comment.Text);
        }
    }

    private static string Required(string value, string name) =>
        string.IsNullOrWhiteSpace(value) ? throw new ScrivenerException($"The parameter {name} must not be empty.") : value;
}