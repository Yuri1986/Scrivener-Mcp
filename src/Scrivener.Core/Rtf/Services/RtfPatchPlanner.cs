using System.Globalization;
using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Rtf.Models;

namespace Scrivener.Core.Rtf.Services;

/// <summary>
/// Turns changes of the text of one document into changes of its RTF source. Refuses whenever the result would depend on a guess:
/// the author's formatting must not change unnoticed.
/// </summary>
internal sealed class RtfPatchPlanner
{
    /// <summary>A place for new text: right before or after a character whose formatting the text takes.</summary>
    private sealed record Place(string Text, RtfUnit Beside, int Position);

    private readonly RtfTextView _view;

    public RtfPatchPlanner(RtfTextView view) => _view = view;

    public IEnumerable<RtfPatch> Plan(RtfHunk hunk)
    {
        // “¶B” and “B¶” leave the same text, but only the second one takes the layout of B away with it.
        if (hunk.Added.Length == 0 && IsBreak(hunk.From) && IsBreak(hunk.To))
        {
            hunk = new RtfHunk(hunk.From + 1, hunk.To + 1, "");
        }

        var removed = Removed(hunk);
        IEnumerable<RtfPatch> cuts = removed.Select(u => new RtfPatch(u.Start, u.End, ""));
        if (hunk.Added.Length == 0)
        {
            return cuts;
        }

        var place = removed.Exists(u => u.IsWord) ? InPlaceOf(removed, hunk.Added) : Between(hunk);
        return cuts.Prepend(new RtfPatch(place.Position, place.Position, Encode(place.Text, place.Beside.UnicodeSkip)));
    }

    private List<RtfUnit> Removed(RtfHunk hunk)
    {
        if (hunk.To == hunk.From)
        {
            return [];
        }

        var units = _view.Map.Units;
        var (first, last) = (_view.Elements[hunk.From].FirstUnit, _view.Elements[hunk.To - 1].LastUnit);
        var isWhole = hunk.Added.Length == 0 && (hunk.From == 0 || IsBreak(hunk.From - 1)) && IsBreak(hunk.To - 1);
        if (isWhole)
        {
            // A whole paragraph goes with its own first line indent, and the next one keeps its own.
            while (first > 0 && IsSpace(units[first - 1]))
            {
                first--;
            }

            while (IsSpace(units[last]))
            {
                last--;
            }
        }

        List<RtfUnit> removed = [.. units.Skip(first).Take(last - first + 1)];
        if (removed.Exists(u => u.Kind is RtfUnitKind.Marker or RtfUnitKind.Object))
        {
            throw new ScrivenerException("The change would remove an image, a table cell or the boundary of a style or annotation. Change the text on each side of it separately.");
        }

        if (removed.Exists(u => u.Kind == RtfUnitKind.Break))
        {
            DemandJoinable(removed[0].Paragraph, removed[^1].Paragraph + (removed[^1].Kind == RtfUnitKind.Break ? 1 : 0), isWhole);
            if (!isWhole && units.Take(first).LastOrDefault(u => u.IsWord) is { } before && units.Skip(last + 1).FirstOrDefault(u => u.IsWord) is { } after
                && before.Style != after.Style)
            {
                throw new ScrivenerException("The change would join paragraphs with a different style. Make this change in Scrivener.");
            }
        }

        return removed;
    }

    /// <summary>A paragraph takes its layout from the end, so a joined one would get that of the last part.</summary>
    private void DemandJoinable(int first, int last, bool isWhole)
    {
        var paragraphs = _view.Map.Paragraphs;
        if (paragraphs.Skip(first).Take(last - first + (isWhole ? 0 : 1)).Any(p => p.IsFixed))
        {
            throw new ScrivenerException("The server does not remove or join list items and table rows. Make this change in Scrivener.");
        }

        if (!isWhole && !paragraphs[first].Format.SequenceEqual(paragraphs[last].Format))
        {
            throw new ScrivenerException("The change would join paragraphs with a different layout (alignment, indents or spacing). Make this change in Scrivener.");
        }
    }

    private Place InPlaceOf(List<RtfUnit> removed, string added)
    {
        List<RtfUnit> words = [.. removed.Where(u => u.IsWord)];
        var first = words[0];
        return !words.TrueForAll(u => u.Format.SequenceEqual(first.Format) && (u.Link, u.Annotation) == (first.Link, first.Annotation))
            ? throw new ScrivenerException(
                $"The words “{string.Concat(removed.Select(u => u.Value)).ReplaceLineEndings(" ")}” have more than one formatting or are only partly a link, comment or footnote, " +
                "so it is unclear what the new words should look like. Replace them in smaller parts.")
            : IsSplittable(added, first)
                ? new Place(added, first, first.Start)
                : throw NoNewItems();
    }

    /// <summary>Finds the text next to which new text can stand without becoming part of a link, a comment or, for a new paragraph, another style.</summary>
    private Place Between(RtfHunk hunk)
    {
        var (added, previous, next) = (hunk.Added, Word(hunk.From - 1), Word(hunk.To));
        var isInsertion = hunk.From == hunk.To;
        var before = previous ?? (isInsertion ? Word(hunk.From - 2) : null);
        var after = next ?? (isInsertion ? Word(hunk.To + 1) : null);
        var places = new List<Place>();
        if (previous is not null)
        {
            places.Add(new Place(added, previous, previous.End));
        }

        // “A + ¶X + ¶B” is the same text as “A¶ + X¶ + B”.
        if (next is null && after is not null && added.StartsWith('\n'))
        {
            places.Add(new Place(added[1..] + "\n", after, after.Start));
        }

        if (next is not null)
        {
            places.Add(new Place(added, next, next.Start));
        }

        if (previous is null && before is not null && added.EndsWith('\n'))
        {
            places.Add(new Place("\n" + added[..^1], before, before.End));
        }

        var isInside = before is not null && after is not null && (before.Link, before.Annotation) == (after.Link, after.Annotation);
        var isOneStyle = before?.Style == after?.Style;
        List<Place> outside = [.. places.Where(p => isInside || p.Beside is { Link: 0, Annotation: 0 })];
        return outside.Count == 0
            ? throw new ScrivenerException(
                "The new text would become part of a link, comment, footnote or annotation. Add it next to other words, for example at the start of the next paragraph.")
            : outside.Where(p => IsSplittable(p.Text, p.Beside))
                .OrderBy(p => p.Beside.Style == 0 || isOneStyle || !p.Text.Contains('\n', StringComparison.Ordinal) ? 0 : 1)
                .FirstOrDefault() ?? throw NoNewItems();
    }

    private static ScrivenerException NoNewItems() => new("The server does not add paragraphs to lists and tables. Make this change in Scrivener.");

    private bool IsSplittable(string added, RtfUnit unit) => !added.Contains('\n', StringComparison.Ordinal) || !_view.Map.Paragraphs[unit.Paragraph].IsFixed;

    private bool IsBreak(int element) => element >= 0 && element < _view.Elements.Count && _view.Elements[element].Value == '\n';

    private static bool IsSpace(RtfUnit unit) => unit is { Kind: RtfUnitKind.Text, Value: not '\n' } && char.IsWhiteSpace(unit.Value);

    /// <summary>The character of the text at this place; <c>null</c> at the edge of a paragraph.</summary>
    private RtfUnit? Word(int element) =>
        element >= 0 && element < _view.Elements.Count && !IsBreak(element) && _view.Map.Units[_view.Elements[element].FirstUnit] is { Kind: RtfUnitKind.Text } unit
            ? unit
            : null;

    private string Encode(string text, int unicodeSkip)
    {
        var fallback = unicodeSkip == 0 ? " " : string.Concat(Enumerable.Repeat("\\'3F", unicodeSkip));
        var code = new StringBuilder();
        foreach (var c in text.Replace("\n", _view.Gap, StringComparison.Ordinal))
        {
            _ = c switch
            {
                '\n' => code.Append("\\par "),
                '\t' => code.Append("\\tab "),
                '\\' or '{' or '}' => code.Append('\\').Append(c),
                < '\u007F' => code.Append(c),
                _ => code.Append(CultureInfo.InvariantCulture, $"\\u{(int)c}{fallback}"),
            };
        }

        return code.ToString();
    }
}