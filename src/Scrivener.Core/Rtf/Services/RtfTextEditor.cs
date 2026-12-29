using System.Text;
using System.Text.RegularExpressions;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Rtf.Models;
using Scrivener.Core.Text.Models;
using Scrivener.Core.Text.Services;

namespace Scrivener.Core.Rtf.Services;

/// <summary>Changes the text of an existing RTF document in place.</summary>
public sealed partial class RtfTextEditor
{
    private readonly CodePages _codePages;
    private readonly RtfDocumentReader _reader;
    private readonly TextDiff _diff;
    private readonly RtfEncoder _encoder;

    public RtfTextEditor(CodePages codePages, RtfDocumentReader reader, TextDiff diff, RtfEncoder encoder)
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

    /// <summary>
    /// Replaces a passage that occurs exactly once. Only the characters that differ change; the rest of the file stays byte for byte.
    /// Refuses when the change would touch something other than text, or when the formatting of the new text is unclear.
    /// </summary>
    /// <param name="rtf">File content.</param>
    /// <param name="find">Plain text of the passage; a line feed is a paragraph end.</param>
    /// <param name="replace">New plain text of the passage.</param>
    /// <returns>The new file content; <c>null</c> when the passage already reads like that, so there is nothing to change.</returns>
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