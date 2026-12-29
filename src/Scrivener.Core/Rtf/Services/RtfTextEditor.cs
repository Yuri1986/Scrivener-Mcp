using System.Text;
using System.Text.RegularExpressions;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Rtf.Abstractions;
using Scrivener.Core.Rtf.Models;
using Scrivener.Core.Text.Abstractions;
using Scrivener.Core.Text.Models;

namespace Scrivener.Core.Rtf.Services;

public sealed partial class RtfTextEditor : IRtfTextEditor
{
    private readonly ICodePages _codePages;
    private readonly IRtfDocumentReader _reader;
    private readonly ITextDiff _diff;
    private readonly IRtfEncoder _encoder;

    public RtfTextEditor(ICodePages codePages, IRtfDocumentReader reader, ITextDiff diff, IRtfEncoder encoder)
    {
        ArgumentNullException.ThrowIfNull(encoder);

        _encoder = encoder;
        ArgumentNullException.ThrowIfNull(codePages);
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(diff);

        _codePages = codePages;
        _reader = reader;
        _diff = diff;
    }

    public byte[]? Replace(byte[] rtf, string find, string replace)
    {
        var view = Read(rtf);
        var (passage, replacement) = (Normalize(find), Normalize(replace));
        var start = Locate(view.Text, passage);
        if (passage == replacement)
        {
            return null;
        }

        var planner = new RtfPatchPlanner(view, _encoder);
        var changed = Encoding.Latin1.GetBytes(view.Map.With(Hunks(passage, replacement, start).SelectMany(planner.Plan)));
        Verify(view, Read(changed), string.Concat(view.Text.AsSpan(0, start), replacement, view.Text.AsSpan(start + passage.Length)));
        return changed;
    }

    /// <summary>Reads the text in two independent ways. An edit is safe only where both agree.</summary>
    private RtfTextView Read(byte[] rtf)
    {
        RtfTextMap map;
        try
        {
            map = new RtfTextMapReader(_codePages, rtf).Read();
        }
        catch (InvalidDataException e)
        {
            throw new ScrivenerException($"The text of this document cannot be edited safely: {e.Message}", e);
        }

        var view = new RtfTextView(map);
        return map.PlainText != _reader.Read(rtf).PlainText || view.Text.Contains("Scrv_", StringComparison.Ordinal) || view.Text.Contains("$Scr_", StringComparison.Ordinal)
            ? throw new ScrivenerException("The text of this document cannot be edited safely: it contains something that this server does not know. Edit it in Scrivener.")
            : view;
    }

    private static int Locate(string text, string passage)
    {
        if (string.IsNullOrWhiteSpace(passage))
        {
            throw new ScrivenerException("Give the passage to replace.");
        }

        var first = text.IndexOf(passage, StringComparison.Ordinal);
        return first < 0
            ? throw new ScrivenerException(
                "The passage does not occur in the document. Give it exactly as in the text, with the same quotation marks and dashes, but without Markdown " +
                "(**, *, #, >, list markers, [^1], link addresses).")
            : text.IndexOf(passage, first + 1, StringComparison.Ordinal) >= 0
                ? throw new ScrivenerException("The passage occurs more than once in the document. Give a longer one, with the words around it.")
                : first;
    }

    private IEnumerable<RtfHunk> Hunks(string passage, string replacement, int start)
    {
        var (from, to) = (start, start);
        var added = new StringBuilder();
        foreach (var (kind, text) in _diff.CompareWords(passage, replacement))
        {
            switch (kind)
            {
                case DiffKind.Removed:
                    to += text.Length;
                    break;
                case DiffKind.Added:
                    added.Append(text);
                    break;
                default:
                    if (to > from || added.Length > 0)
                    {
                        yield return new RtfHunk(from, to, added.ToString());
                    }

                    added.Clear();
                    from = to += text.Length;
                    break;
            }
        }

        if (to > from || added.Length > 0)
        {
            yield return new RtfHunk(from, to, added.ToString());
        }
    }

    private static void Verify(RtfTextView before, RtfTextView after, string expected)
    {
        if (before.Map.Structure != after.Map.Structure)
        {
            throw new ScrivenerException("The change would remove all the text of a link, comment, footnote or annotation. Leave part of it, or make this change in Scrivener.");
        }

        if (after.Text != Normalize(expected).Trim())
        {
            throw new ScrivenerException("The change could not be made exactly as asked, so nothing was written. Make it in Scrivener or in smaller parts.");
        }
    }

    /// <summary>Puts a text given from outside into the form of <see cref="RtfTextView.Text"/>.</summary>
    private static string Normalize(string text) => Gaps().Replace(text.ReplaceLineEndings("\n"), "\n");

    [GeneratedRegex(RtfTextView.Gaps)]
    private static partial Regex Gaps();
}
