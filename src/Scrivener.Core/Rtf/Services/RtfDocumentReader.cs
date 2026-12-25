using System.Globalization;
using System.Text.RegularExpressions;

using Scrivener.Core.Rtf.Abstractions;
using Scrivener.Core.Rtf.Models;
using Scrivener.Core.Text.Abstractions;

namespace Scrivener.Core.Rtf.Services;

public sealed partial class RtfDocumentReader : IRtfDocumentReader
{
    private readonly ICodePages _codePages;

    public RtfDocumentReader(ICodePages codePages)
    {
        ArgumentNullException.ThrowIfNull(codePages);

        _codePages = codePages;
    }

    public RtfDocument Read(ReadOnlySpan<byte> rtf, Func<int, StyleRole>? styleOf = null) =>
        new(ResolveMarkers(new RtfReader(_codePages).Read(rtf), styleOf ?? (_ => StyleRole.Other)));

    /// <summary>
    /// Turns Scrivener's text markers into a style. A marker may be split between RTF groups, so it is searched for in the assembled
    /// paragraph text. An annotation or a style can span several paragraphs, and Scrivener often opens a style already at the end of the
    /// previous paragraph, so what counts is the style of the text, not the position of the marker.
    /// </summary>
    private static List<RtfParagraph> ResolveMarkers(IReadOnlyList<RtfParagraph> source, Func<int, StyleRole> styleOf)
    {
        var result = new List<RtfParagraph>(source.Count);
        var inAnnotation = false;
        var openHeading = 0;
        var openStyle = StyleRole.Other;
        var inCode = false;
        foreach (var paragraph in source)
        {
            var text = string.Concat(paragraph.Runs.Select(r => r.Text));
            var styles = paragraph.Runs.SelectMany(r => Enumerable.Repeat(r.Style, r.Text.Length)).ToArray();
            var runs = new RunBuilder();
            var position = 0;
            var heading = 0;
            var style = StyleRole.Other;
            var hasText = false;
            foreach (Match marker in Markers().Matches(text))
            {
                Copy(position, marker.Index);
                position = marker.Index + marker.Length;
                if (marker.Groups["style"].Success)
                {
                    var closes = marker.Value[1] == '!';
                    var number = int.Parse(marker.Groups["number"].ValueSpan, CultureInfo.InvariantCulture);
                    if (marker.Groups["style"].Value == "H")
                    {
                        openHeading = closes ? 0 : number;
                    }
                    else if (marker.Groups["style"].Value == "Ps")
                    {
                        openStyle = closes ? StyleRole.Other : styleOf(number);
                        // An empty line of code has only markers.
                        style = hasText || openStyle == StyleRole.Other ? style : openStyle;
                    }
                    else if (marker.Groups["style"].Value == "Cs")
                    {
                        inCode = !closes && styleOf(number) == StyleRole.CodeSpan;
                    }
                }
                else
                {
                    inAnnotation = marker.Groups["start"].Success;
                }
            }

            Copy(position, text.Length);
            if (!hasText && style == StyleRole.Other)
            {
                style = openStyle;
            }

            result.Add(paragraph with { Runs = runs.Build(), HeadingLevel = heading, IsQuote = style == StyleRole.Quote, IsCode = style == StyleRole.Code });

            void Copy(int from, int to)
            {
                if (!hasText && !string.IsNullOrWhiteSpace(text[from..to]))
                {
                    (hasText, style, heading) = (true, openStyle, openHeading);
                }

                for (var i = from; i < to; i++)
                {
                    runs.Append(text[i], styles[i] with { Annotation = inAnnotation, Code = inCode });
                }
            }
        }

        while (result.Count > 0 && result[^1].Text.Length == 0)
        {
            result.RemoveAt(result.Count - 1);
        }

        return result;
    }

    // Scr_H is the heading level and Scr_Ps the style number from content.styles (docs/FORMAT.md, 3.2). Other styles are skipped.
    [GeneratedRegex(@"(?<start>\{\\Scrv_annot(?:\s*\\color=\{[^}]*\})?\s*\\text=)|(?<end>\s?\\end_Scrv_annot\})|<!?\$Scr_(?<style>\w+)::(?<number>\d{1,9})>")]
    private static partial Regex Markers();
}