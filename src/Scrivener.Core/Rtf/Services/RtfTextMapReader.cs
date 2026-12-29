using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

using Scrivener.Core.Rtf.Models;
using Scrivener.Core.Text.Abstractions;

namespace Scrivener.Core.Rtf.Services;

/// <summary>
/// Reads one RTF file into a <see cref="RtfTextMap"/>. Follows the same rules as <see cref="RtfReader"/>, but remembers where every
/// character is written, so that an edit can leave the rest of the file as it is. Stops at anything it could place wrongly.
/// </summary>
internal sealed partial class RtfTextMapReader
{
    private enum Destination
    {
        Body,
        Skip,
        FontTable,
    }

    private record struct State(
        Destination Destination, int Font, int UnicodeSkip, int Field, bool InResult, ImmutableSortedDictionary<string, int> Format,
        ImmutableSortedDictionary<string, int> Layout);

    /// <summary>A piece of the source that is not text. A control word is kept without its delimiter, which an edit may add or drop.</summary>
    private readonly record struct Piece(int Start, int End, bool IsWord);

    private static readonly ImmutableSortedDictionary<string, int> NoFormat = ImmutableSortedDictionary.Create<string, int>(StringComparer.Ordinal);

    private static readonly FrozenSet<string> CharacterWords = new[]
    {
        "b", "i", "strike", "striked", "sub", "super", "scaps", "caps", "outl", "shad", "embo", "impr", "v", "f", "fs", "cf", "cb", "highlight",
        "chcbpat", "up", "dn", "expnd", "expndtw", "kerning", "ulc",
    }.ToFrozenSet(StringComparer.Ordinal);

    private static readonly FrozenSet<string> LayoutWords = new[]
    {
        "li", "ri", "fi", "lin", "rin", "sa", "sb", "sl", "slmult", "ls", "ilvl", "keep", "keepn", "pagebb", "rtlpar",
    }.ToFrozenSet(StringComparer.Ordinal);

    private readonly ICodePages _codePages;
    private readonly string _source;
    private readonly Stack<State> _stack = new();
    private readonly Dictionary<int, int> _fontCodePages = [];
    private readonly List<RtfUnit> _units = [];
    private readonly List<RtfLayout> _paragraphs = [];
    private readonly List<Piece> _pieces = [];
    private readonly HashSet<int> _openWords = [];
    private State _state = new(Destination.Body, 0, 1, 0, false, NoFormat, NoFormat);
    private int _ansiCodePage = 1252;
    private int _toSkip;
    private bool _ignorable;
    private bool _inRow;
    private bool _isFixed;
    private int _paragraphStart;
    private int _fields;
    private int _annotations;
    private int _annotation;
    private int _styles;
    private int _style;

    public RtfTextMapReader(ICodePages codePages, byte[] rtf)
    {
        _codePages = codePages;
        // Latin1 maps bytes to characters one to one.
        _source = Encoding.Latin1.GetString(rtf);
    }

    public RtfTextMap Read()
    {
        if (!_source.StartsWith("{\\rtf", StringComparison.Ordinal))
        {
            throw new InvalidDataException("The file does not start with an RTF header.");
        }

        var i = 0;
        while (i < _source.Length)
        {
            i = ReadNext(i);
        }

        return _stack.Count == 0
            ? new RtfTextMap(_source, _units, _paragraphs, _openWords, Structure())
            : throw new InvalidDataException("The RTF is truncated (unclosed group).");
    }

    private int ReadNext(int i)
    {
        switch (_source[i])
        {
            case '{':
                Keep(i, i + 1);
                (_toSkip, _ignorable) = (0, false);
                _stack.Push(_state);
                return i + 1;
            case '}':
                Keep(i, i + 1);
                (_toSkip, _ignorable) = (0, false);
                if (_stack.Count == 1)
                {
                    // The layout of the last paragraph ends with the document.
                    EndParagraph();
                }

                _state = _stack.TryPop(out var outer) ? outer : throw new InvalidDataException("Unbalanced brace in the RTF.");
                return i + 1;
            case '\\' when i + 1 < _source.Length:
                return ReadControl(i);
            case '\r' or '\n' or '\0':
                Keep(i, i + 1);
                return i + 1;
            default:
                AddByte((byte)_source[i], i, i + 1);
                return i + 1;
        }
    }

    private int ReadControl(int start)
    {
        var i = start + 1;
        var c = _source[i];
        if (!char.IsAsciiLetter(c))
        {
            i++;
            switch (c)
            {
                case '\'' when i + 2 <= _source.Length
                    && byte.TryParse(_source.AsSpan(i, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value):
                    AddByte(value, start, i + 2);
                    return i + 2;
                case '\\' or '{' or '}':
                    AddByte((byte)c, start, i);
                    break;
                case '~':
                    Add('\u00A0', start, i);
                    break;
                case '_':
                    Add('\u2011', start, i);
                    break;
                case '\r' or '\n':
                    EndLine(start, i);
                    break;
                default:
                    _ignorable = c == '*' || _ignorable;
                    Keep(start, i);
                    break;
            }

            return i;
        }

        while (i < _source.Length && char.IsAsciiLetter(_source[i]))
        {
            i++;
        }

        var word = _source[(start + 1)..i];
        var number = i;
        if (i < _source.Length && _source[i] == '-')
        {
            i++;
        }

        while (i < _source.Length && char.IsAsciiDigit(_source[i]))
        {
            i++;
        }

        int? parameter = int.TryParse(_source.AsSpan(number, i - number), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var parsed) ? parsed : null;
        var end = i;
        if (i < _source.Length && _source[i] == ' ')
        {
            i++;
        }
        else
        {
            _openWords.Add(i);
        }

        if (!AddCharacter(word, parameter, start, i))
        {
            _pieces.Add(new Piece(start, end, IsWord: true));
            Apply(word, parameter, start, i);
        }

        _ignorable = false;
        return i;
    }

    /// <summary>Control words that are part of the text and that an edit may remove.</summary>
    private bool AddCharacter(string word, int? parameter, int start, int end)
    {
        if (_state.Destination != Destination.Body)
        {
            return false;
        }

        switch (word)
        {
            case "u" when parameter is { } code:
                AddUnit(RtfUnitKind.Text, unchecked((char)code), start, end);
                _toSkip = _state.UnicodeSkip;
                return true;
            case "tab" when !_inRow:
                Add('\t', start, end);
                return true;
            case "par" when !_inRow:
                EndLine(start, end);
                return true;
            default:
                if (!RtfVocabulary.Characters.TryGetValue(word, out var character))
                {
                    return false;
                }

                Add(character, start, end);
                return true;
        }
    }

    private void Apply(string word, int? parameter, int start, int end)
    {
        var isBody = _state.Destination == Destination.Body;
        switch (word)
        {
            case "bin":
                throw new InvalidDataException("The RTF contains binary data.");
            case "uc":
                _state.UnicodeSkip = parameter ?? 1;
                break;
            case "ansicpg":
                _ansiCodePage = parameter ?? 1252;
                break;
            case "fcharset" when _state.Destination == Destination.FontTable:
                _fontCodePages[_state.Font] = RtfVocabulary.CodePages.GetValueOrDefault(parameter ?? 0, _ansiCodePage);
                break;
            case "trowd" when isBody && !_inRow:
                if (_units.Count > _paragraphStart)
                {
                    EndParagraph(new Range(start, start));
                }

                _inRow = true;
                break;
            case "row" when isBody:
                EndParagraph(new Range(start, end));
                _inRow = false;
                break;
            case "sect" or "page" when isBody:
                EndParagraph(new Range(start, end));
                break;
            case "cell" when isBody:
                AddUnit(RtfUnitKind.Object, '\t', start, end);
                break;
            case "par" or "tab" when isBody:
                // Inside a table row.
                AddUnit(RtfUnitKind.Object, ' ', start, end);
                break;
            case "field":
                (_state.Field, _state.InResult) = (++_fields, false);
                break;
            case "fldrslt":
                _state.InResult = true;
                break;
            case "fonttbl":
                _state.Destination = Destination.FontTable;
                break;
            case "pict":
                if (isBody)
                {
                    AddUnit(RtfUnitKind.Object, RtfDocument.ImageCharacter, start, end);
                }

                _state.Destination = Destination.Skip;
                break;
            case "listtext":
                _isFixed |= isBody;
                _state.Destination = Destination.Skip;
                break;
            case "shppict":
                break;
            default:
                if (word == "fldinst" || RtfVocabulary.SkippedGroups.Contains(word) || _ignorable)
                {
                    _state.Destination = Destination.Skip;
                }

                SetFormat(word, parameter ?? 1);
                break;
        }
    }

    private void SetFormat(string word, int value)
    {
        switch (word)
        {
            case "plain":
                _state.Format = NoFormat;
                break;
            case "pard":
                _state.Layout = NoFormat;
                break;
            case "nosupersub":
                _state.Format = _state.Format.Remove("sub").Remove("super");
                break;
            case "ql" or "qc" or "qr" or "qj":
                _state.Layout = word == "ql" ? _state.Layout.Remove("q") : _state.Layout.SetItem("q", word[1]);
                break;
            case "tx":
                _state.Layout = _state.Layout.SetItem($"tx{value}", 1);
                break;
            case "f":
                _state.Font = value;
                _state.Format = With(_state.Format, word, value);
                break;
            default:
                if (CharacterWords.Contains(word))
                {
                    // 24 half-points is the size that RTF assumes when none is given.
                    _state.Format = With(_state.Format, word, word == "fs" && value == 24 ? 0 : value);
                }
                else if (word.StartsWith("ul", StringComparison.Ordinal))
                {
                    var others = _state.Format.RemoveRange(_state.Format.Keys.Where(k => k != "ulc" && k.StartsWith("ul", StringComparison.Ordinal)));
                    _state.Format = word == "ulnone" ? others : With(others, word, value);
                }
                else if (LayoutWords.Contains(word))
                {
                    _state.Layout = With(_state.Layout, word, value);
                }

                break;
        }

        static ImmutableSortedDictionary<string, int> With(ImmutableSortedDictionary<string, int> format, string word, int value) =>
            value == 0 ? format.Remove(word) : format.SetItem(word, value);
    }

    private void AddByte(byte value, int start, int end)
    {
        if (value < 0x80 || _toSkip > 0 || _state.Destination != Destination.Body)
        {
            Add((char)value, start, end);
            return;
        }

        var encoding = _codePages.EncodingOf(_fontCodePages.GetValueOrDefault(_state.Font, _ansiCodePage));
        Add(encoding.IsSingleByte ? encoding.GetString([value])[0] : throw new InvalidDataException("The text uses a multi-byte code page."), start, end);
    }

    /// <summary>Adds a character, unless it is the fallback of the preceding <c>\uN</c>.</summary>
    private void Add(char value, int start, int end)
    {
        if (_state.Destination != Destination.Body)
        {
            _toSkip = Math.Max(0, _toSkip - 1);
            Keep(start, end);
        }
        else if (_toSkip == 0)
        {
            AddUnit(RtfUnitKind.Text, value, start, end);
        }
        else
        {
            _toSkip--;
            _units[^1] = _units[^1].End == start ? _units[^1] with { End = end } : throw new InvalidDataException("A character is separated from its fallback.");
        }
    }

    private void AddUnit(RtfUnitKind kind, char value, int start, int end) => _units.Add(new RtfUnit(
        kind, value, start, end, _paragraphs.Count, _state.Format, _state.InResult ? _state.Field : 0, _state.UnicodeSkip));

    private void EndLine(int start, int end)
    {
        if (_state.Destination != Destination.Body || _inRow)
        {
            Keep(start, end);
            return;
        }

        ResolveMarkers();
        AddUnit(RtfUnitKind.Break, '\n', start, end);
        CloseParagraph();
    }

    /// <summary>Ends a paragraph at something other than a paragraph end, which has to stay.</summary>
    private void EndParagraph(Range end)
    {
        ResolveMarkers();
        AddUnit(RtfUnitKind.Object, '\n', end.Start.Value, end.End.Value);
        CloseParagraph();
    }

    private void EndParagraph()
    {
        ResolveMarkers();
        CloseParagraph();
    }

    private void CloseParagraph()
    {
        _paragraphs.Add(new RtfLayout(_state.Layout, _isFixed || _inRow || _state.Layout.ContainsKey("ls")));
        _isFixed = false;
        _paragraphStart = _units.Count;
    }

    /// <summary>A marker may be split between groups, so it is searched for in the assembled text, as in <see cref="RtfDocumentReader"/>.</summary>
    private void ResolveMarkers()
    {
        var text = string.Concat(_units.Skip(_paragraphStart).Select(u => u.Value));
        var position = 0;
        foreach (Match marker in Markers().Matches(text))
        {
            Mark(position, marker.Index);
            position = marker.Index + marker.Length;
            for (var i = marker.Index; i < position; i++)
            {
                _units[_paragraphStart + i] = _units[_paragraphStart + i] with { Kind = RtfUnitKind.Marker };
            }

            if (marker.Groups["style"] is not { Success: true, Value: var style })
            {
                _annotation = marker.Groups["start"].Success ? ++_annotations : 0;
            }
            else if (style is "Ps" or "H")
            {
                _style = marker.Value[1] == '!' ? 0 : ++_styles;
            }
        }

        Mark(position, text.Length);

        void Mark(int from, int to)
        {
            for (var i = _paragraphStart + from; i < _paragraphStart + to; i++)
            {
                _units[i] = _units[i] with { Annotation = _annotation, Style = _style };
            }
        }
    }

    private void Keep(int start, int end)
    {
        if (_pieces.Count > 0 && _pieces[^1] is { IsWord: false } last && last.End == start)
        {
            _pieces[^1] = last with { End = end };
        }
        else
        {
            _pieces.Add(new Piece(start, end, IsWord: false));
        }
    }

    /// <summary>The source without the text, and which links and annotations still have some.</summary>
    private string Structure()
    {
        var structure = new StringBuilder();
        foreach (var (start, end, isWord) in _pieces
            .Concat(_units.Where(u => u.Kind == RtfUnitKind.Marker).Select(u => new Piece(u.Start, u.End, IsWord: false)))
            .OrderBy(p => p.Start))
        {
            structure.Append(_source, start, end - start).Append(isWord ? " " : "");
        }

        List<RtfUnit> words = [.. _units.Where(u => u.IsWord)];
        structure.Append("\nlinks ").AppendJoin(' ', words.Select(u => u.Link).Where(l => l > 0).Distinct());
        structure.Append("\nannotations ").AppendJoin(' ', words.Select(u => u.Annotation).Where(a => a > 0).Distinct());
        return structure.ToString();
    }

    [GeneratedRegex(RtfVocabulary.MarkerPattern)]
    private static partial Regex Markers();
}