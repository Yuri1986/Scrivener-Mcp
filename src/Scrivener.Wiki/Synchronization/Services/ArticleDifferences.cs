using System.Text;
using System.Text.RegularExpressions;

using Scrivener.Core.Text.Models;
using Scrivener.Core.Text.Services;
using Scrivener.Core.Writing.Models;
using Scrivener.Wiki.Storage.Models;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Wiki.Synchronization.Services;

/// <summary>Splits two versions of an article into numbered differences and joins them again by the author's choices.</summary>
public sealed partial class ArticleDifferences
{
    private readonly TextDiff _diff;

    public ArticleDifferences(TextDiff diff)
    {
        ArgumentNullException.ThrowIfNull(diff);

        _diff = diff;
    }

    /// <summary>Line of a file with its own ending.</summary>
    private sealed record Line(string Text, string End);

    /// <summary>Consecutive lines that are the same on both sides, or one difference.</summary>
    private sealed record Block(List<Line> Wiki, List<Line> Scrivener, bool IsSame);

    public IReadOnlyList<ArticleDifference> Between(WikiArticle wiki, WikiArticle scrivener, WikiState last)
    {
        var result = new List<ArticleDifference>();
        var known = last.Article.Split('\n').ToHashSet(StringComparer.Ordinal);
        var heading = "";
        foreach (var block in Blocks(wiki.Body, scrivener.Body))
        {
            if (!block.IsSame)
            {
                result.Add(new ArticleDifference(
                    result.Count + 1, ArticlePart.Content, heading, Text(block.Wiki), Text(block.Scrivener), Origin(block, known)));
            }

            heading = block.Wiki.Select(l => Heading().Match(l.Text)).LastOrDefault(m => m.Success)?.Groups["text"].Value ?? heading;
        }

        AddField(ArticlePart.Title, wiki.Title, scrivener.Title, last.Title ?? "");
        AddField(ArticlePart.Synopsis, Trimmed(wiki.Summary), Trimmed(scrivener.Summary), last.Synopsis);
        AddField(ArticlePart.Keywords, Joined(wiki.Tags), Joined(scrivener.Tags), Joined(last.Keywords));
        return result;

        void AddField(ArticlePart part, string fromWiki, string fromScrivener, string before)
        {
            if (fromWiki != fromScrivener)
            {
                var changed = fromWiki == before ? ChangedIn.Scrivener : fromScrivener == before ? ChangedIn.Wiki : ChangedIn.Both;
                result.Add(new ArticleDifference(result.Count + 1, part, "", fromWiki, fromScrivener, changed));
            }
        }
    }

    /// <summary>The article from the wiki with the chosen differences taken from Scrivener. <paramref name="choices"/> has every number.</summary>
    public WikiArticle Merge(WikiArticle wiki, WikiArticle scrivener, WikiState last, IReadOnlyDictionary<int, ArticleSide> choices)
    {
        var number = 0;
        var lines = new List<Line>();
        foreach (var block in Blocks(wiki.Body, scrivener.Body))
        {
            lines.AddRange(block.IsSame || choices[++number] == ArticleSide.Wiki ? block.Wiki : block.Scrivener);
        }

        var body = new StringBuilder();
        var newLine = wiki.Body.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        for (var i = 0; i < lines.Count; i++)
        {
            // Only the last line of a file may have no ending, and a choice can put it before another one.
            body.Append(lines[i].Text).Append(lines[i].End.Length == 0 && i < lines.Count - 1 ? newLine : lines[i].End);
        }

        var fields = Between(wiki, scrivener, last)
            .Where(d => d.Part != ArticlePart.Content && choices[d.Number] == ArticleSide.Scrivener).Select(d => d.Part).ToHashSet();
        return wiki.With(
            body.ToString(),
            fields.Contains(ArticlePart.Title) ? scrivener.Title : null,
            fields.Contains(ArticlePart.Synopsis) ? scrivener.Summary : null,
            fields.Contains(ArticlePart.Keywords) ? scrivener.Tags : null);
    }

    private List<Block> Blocks(string wiki, string scrivener)
    {
        var (before, after) = (Lines(wiki), Lines(scrivener));
        var pieces = _diff.Compare([.. before.Select(l => l.Text)], [.. after.Select(l => l.Text)]);
        var result = new List<Block>();
        int from = 0, to = 0, index = 0;
        while (index < pieces.Count)
        {
            var same = pieces[index].Kind == DiffKind.Same;
            var run = pieces.Skip(index).TakeWhile(p => p.Kind == DiffKind.Same == same).ToList();
            var removed = before.GetRange(from, run.Count(p => p.Kind != DiffKind.Added));
            var added = after.GetRange(to, run.Count(p => p.Kind != DiffKind.Removed));
            if (same || (removed.TrueForAll(IsBlank) && added.TrueForAll(IsBlank)))
            {
                // Spacing alone is not worth a question; the wiki keeps its own.
                result.Add(new Block(removed, added, IsSame: true));
            }
            else if (removed.Count == added.Count && !removed.Exists(IsBlank) && !added.Exists(IsBlank))
            {
                // Every line is a paragraph, so neighbouring changed paragraphs are separate choices.
                result.AddRange(removed.Zip(added, (w, s) => new Block([w], [s], IsSame: false)));
            }
            else
            {
                result.Add(new Block(removed, added, IsSame: false));
            }

            from += removed.Count;
            to += added.Count;
            index += run.Count;
        }

        return result;
    }

    private static ChangedIn Origin(Block block, HashSet<string> known)
    {
        var inWiki = block.Wiki.Exists(l => !known.Contains(l.Text));
        var inScrivener = block.Scrivener.Exists(l => !known.Contains(l.Text));
        return (inWiki, inScrivener) switch
        {
            (true, false) => ChangedIn.Wiki,
            (false, true) => ChangedIn.Scrivener,
            // Nothing new on either side: the text was removed on the side that does not have it.
            (false, false) when block.Scrivener.TrueForAll(IsBlank) => ChangedIn.Scrivener,
            (false, false) when block.Wiki.TrueForAll(IsBlank) => ChangedIn.Wiki,
            _ => ChangedIn.Both,
        };
    }

    private static List<Line> Lines(string text)
    {
        var result = new List<Line>();
        var start = 0;
        foreach (Match match in LineEnd().Matches(text))
        {
            result.Add(new Line(text[start..match.Index], match.Value));
            start = match.Index + match.Length;
        }

        if (start < text.Length)
        {
            result.Add(new Line(text[start..], ""));
        }

        return result;
    }

    private static bool IsBlank(Line line) => string.IsNullOrWhiteSpace(line.Text);

    private static string Text(IEnumerable<Line> lines) => string.Join('\n', lines.Select(l => l.Text)).Trim('\n');

    private static string Trimmed(string text) => text.ReplaceLineEndings("\n").Trim();

    private static string Joined(IEnumerable<string> names) => string.Join(", ", names);

    [GeneratedRegex(@"\r\n|\r|\n")]
    private static partial Regex LineEnd();

    [GeneratedRegex(@"\A#{1,6}[ \t]+(?<text>.+?)[ \t#]*\z")]
    private static partial Regex Heading();
}