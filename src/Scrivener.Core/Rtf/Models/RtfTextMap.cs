using System.Text;

namespace Scrivener.Core.Rtf.Models;

/// <summary>The text of an RTF document with the place of every character in the source.</summary>
/// <param name="Source">The file, one character per byte.</param>
/// <param name="Units">Characters in document order.</param>
/// <param name="Paragraphs">Layout of each paragraph.</param>
/// <param name="OpenWords">Ends of the control words with no delimiter: a letter, digit or space put there would become part of the word.</param>
/// <param name="Structure">Everything apart from the plain text and the paragraph ends. Two documents with the same structure differ only in their text.</param>
internal sealed record RtfTextMap(
    string Source, IReadOnlyList<RtfUnit> Units, IReadOnlyList<RtfLayout> Paragraphs, IReadOnlySet<int> OpenWords, string Structure)
{
    /// <summary>The same text as <see cref="RtfDocument.PlainText"/>, which is read independently.</summary>
    public string PlainText => string.Join('\n', Units
        .Where(u => u.Kind != RtfUnitKind.Marker)
        .GroupBy(u => u.Paragraph)
        .Aggregate(new string[Paragraphs.Count], (lines, paragraph) =>
        {
            lines[paragraph.Key] = string.Concat(paragraph.Where(u => u.Value != RtfDocument.ImageCharacter && !(u.Kind != RtfUnitKind.Text && u.Value == '\n'))
                .Select(u => u.Value)).TrimEnd();
            return lines;
        })).TrimEnd();

    /// <summary>The source with the patches applied. Everything outside them stays as it is.</summary>
    public string With(IEnumerable<RtfPatch> patches)
    {
        var result = new StringBuilder(Source.Length);
        var position = 0;
        var isWordOpen = false;
        foreach (var patch in patches.OrderBy(p => p.Start).ThenBy(p => p.End))
        {
            Copy(patch.Start);
            if (patch.Code.Length > 0)
            {
                Append(patch.Code);
                isWordOpen = false;
            }

            position = Math.Max(position, patch.End);
        }

        Copy(Source.Length);
        return result.ToString();

        void Copy(int to)
        {
            if (to > position)
            {
                Append(Source[position..to]);
                isWordOpen = OpenWords.Contains(to);
                position = to;
            }
        }

        void Append(string code)
        {
            // Without a delimiter, “\b0” before “12” would become “\b012”.
            result.Append(isWordOpen && (char.IsAsciiLetterOrDigit(code[0]) || code[0] is ' ' or '-') ? " " : "").Append(code);
        }
    }
}