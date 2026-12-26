using System.Globalization;
using System.Text;

using Scrivener.Core.Rtf.Models;
using Scrivener.Core.Text.Abstractions;


namespace Scrivener.Core.Rtf.Services;

/// <summary>
/// RTF reader for the subset used by Scrivener on Windows (docs/FORMAT.md, 3.2).
/// Takes non-ASCII characters from <c>\uN</c>; decodes <c>\'xx</c> by the font's <c>\fcharset</c>, then by <c>\ansicpg</c>.
/// </summary>
internal sealed class RtfReader
{
    private enum Destination
    {
        Body,
        Skip,
        FontTable,
        FieldInstruction,
        ListMarker,
    }

    private sealed class Field
    {
        public StringBuilder Instruction { get; } = new();

        public string? Target
        {
            get
            {
                var text = Instruction.ToString();
                var start = text.IndexOf('"', StringComparison.Ordinal);
                var end = text.LastIndexOf('"');
                return text.Contains("HYPERLINK", StringComparison.OrdinalIgnoreCase) && end > start
                    ? text[(start + 1)..end]
                    : null;
            }
        }
    }

    private record struct State(Destination Destination, bool Bold, bool Italic, bool Strikethrough, bool Highlight, int Font, int UnicodeSkip, Field? Field, bool InResult);

    private readonly Stack<State> _stack = new();
    private readonly Dictionary<int, int> _fontCodePages = [];
    private readonly List<RtfParagraph> _paragraphs = [];
    private readonly RunBuilder _runs = new();
    private readonly StringBuilder _listMarker = new();
    private readonly List<byte> _pendingBytes = [];
    private int _listLevel;
    private bool _inRow;
    private bool _isLastRow;
    private State _state = new(Destination.Body, false, false, false, false, 0, 1, null, false);
    private int _ansiCodePage = 1252;
    private int _toSkip;
    private bool _ignorable;

    private readonly ICodePages _codePages;

    public RtfReader(ICodePages codePages) => _codePages = codePages;

    public IReadOnlyList<RtfParagraph> Read(ReadOnlySpan<byte> rtf)
    {
        if (!rtf.StartsWith("{\\rtf"u8))
        {
            throw new InvalidDataException("The file does not start with an RTF header.");
        }

        Run(rtf);
        return _paragraphs;
    }

    private void Run(ReadOnlySpan<byte> rtf)
    {
        var i = 0;
        while (i < rtf.Length)
        {
            var c = (char)rtf[i++];
            switch (c)
            {
                case '{':
                    FlushBytes();
                    _toSkip = 0;
                    _ignorable = false;
                    _stack.Push(_state);
                    break;
                case '}':
                    FlushBytes();
                    _toSkip = 0;
                    _ignorable = false;
                    if (_stack.Count == 0)
                    {
                        throw new InvalidDataException("Unbalanced brace in the RTF.");
                    }

                    _state = _stack.Pop();
                    break;
                case '\\' when i < rtf.Length:
                    i = ReadControl(rtf, i);
                    break;
                case '\r' or '\n' or '\0':
                    break;
                default:
                    AppendByte(rtf[i - 1]);
                    break;
            }
        }

        FlushBytes();
        if (_stack.Count != 0)
        {
            throw new InvalidDataException("The RTF is truncated (unclosed group).");
        }

        EndParagraph();
    }

    private int ReadControl(ReadOnlySpan<byte> rtf, int i)
    {
        var c = (char)rtf[i];
        if (!char.IsAsciiLetter(c))
        {
            i++;
            switch (c)
            {
                case '\'' when i + 2 <= rtf.Length
                    && byte.TryParse(rtf.Slice(i, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value):
                    AppendByte(value);
                    return i + 2;
                case '\\' or '{' or '}':
                    AppendByte((byte)c);
                    break;
                case '~':
                    AppendChar('\u00A0');
                    break;
                case '_':
                    AppendChar('\u2011');
                    break;
                case '*':
                    _ignorable = true;
                    break;
                case '\r' or '\n':
                    Control("par", null);
                    break;
            }

            return i;
        }

        var start = i;
        while (i < rtf.Length && char.IsAsciiLetter((char)rtf[i]))
        {
            i++;
        }

        var word = Encoding.ASCII.GetString(rtf[start..i]);
        var numberStart = i;
        if (i < rtf.Length && rtf[i] == '-')
        {
            i++;
        }

        while (i < rtf.Length && char.IsAsciiDigit((char)rtf[i]))
        {
            i++;
        }

        int? parameter = int.TryParse(rtf[numberStart..i], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;
        if (i < rtf.Length && rtf[i] == ' ')
        {
            i++;
        }

        Control(word, parameter);
        return i;
    }

    private void Control(string word, int? parameter)
    {
        FlushBytes();
        var isIgnorable = _ignorable;
        _ignorable = false;
        var on = parameter != 0;
        switch (word)
        {
            case "u" when parameter is { } code:
                _toSkip = 0;
                AppendChar(unchecked((char)code));
                _toSkip = _state.UnicodeSkip;
                break;
            case "uc":
                _state.UnicodeSkip = parameter ?? 1;
                break;
            case "ansicpg":
                _ansiCodePage = parameter ?? 1252;
                break;
            case "b":
                _state.Bold = on;
                break;
            case "i":
                _state.Italic = on;
                break;
            case "strike":
                _state.Strikethrough = on;
                break;
            case "highlight":
                _state.Highlight = on;
                break;
            case "plain":
                _state.Bold = _state.Italic = _state.Strikethrough = _state.Highlight = false;
                break;
            case "f":
                _state.Font = parameter ?? 0;
                break;
            case "fcharset" when _state.Destination == Destination.FontTable:
                _fontCodePages[_state.Font] = CodePageOf(parameter ?? 0);
                break;
            case "trowd" when _state.Destination == Destination.Body:
                // The row definition is repeated after the cells, already inside the row.
                if (!_inRow)
                {
                    if (_runs.Length > 0)
                    {
                        EndParagraph();
                    }

                    _inRow = true;
                    _isLastRow = false;
                }

                break;
            case "lastrow":
                _isLastRow = true;
                break;
            case "row" when _state.Destination == Destination.Body:
                EndParagraph();
                _inRow = false;
                break;
            case "par" when _inRow:
                AppendChar(' ');
                break;
            case "par" or "sect" or "page":
                if (_state.Destination == Destination.Body)
                {
                    EndParagraph();
                }

                break;
            case "line":
                AppendChar('\n');
                break;
            case "cell":
                AppendChar('\t');
                break;
            case "tab":
                // In a table row a tab separates cells.
                AppendChar(_inRow ? ' ' : '\t');
                break;
            case "emdash":
                AppendChar('—');
                break;
            case "endash":
                AppendChar('–');
                break;
            case "bullet":
                AppendChar('•');
                break;
            case "lquote":
                AppendChar('‘');
                break;
            case "rquote":
                AppendChar('’');
                break;
            case "ldblquote":
                AppendChar('“');
                break;
            case "rdblquote":
                AppendChar('”');
                break;
            case "field":
                _state.Field = new Field();
                _state.InResult = false;
                break;
            case "fldinst":
                _state.Destination = Destination.FieldInstruction;
                break;
            case "fldrslt":
                _state.InResult = true;
                break;
            case "listtext":
                _state.Destination = Destination.ListMarker;
                break;
            case "ilvl":
                _listLevel = parameter ?? 0;
                break;
            case "fonttbl":
                _state.Destination = Destination.FontTable;
                break;
            case "pict":
                if (_state.Destination == Destination.Body)
                {
                    FlushBytes();
                    _runs.Append(RtfDocument.ImageCharacter, default);
                }

                _state.Destination = Destination.Skip;
                break;
            case "shppict":
                // A starred group, but with an image inside. Its nonshppict counterpart is the same image a second time.
                break;
            case "colortbl" or "stylesheet" or "info" or "nonshppict" or "header" or "footer" or "listtable" or "listoverridetable":
                _state.Destination = Destination.Skip;
                break;
            default:
                if (isIgnorable)
                {
                    _state.Destination = Destination.Skip;
                }

                break;
        }
    }

    private void AppendByte(byte value)
    {
        if (_toSkip > 0)
        {
            _toSkip--;
            return;
        }

        _pendingBytes.Add(value);
    }

    private void FlushBytes()
    {
        if (_pendingBytes.Count == 0)
        {
            return;
        }

        var codePage = _fontCodePages.GetValueOrDefault(_state.Font, _ansiCodePage);
        var text = _codePages.EncodingOf(codePage).GetString([.. _pendingBytes]);
        _pendingBytes.Clear();
        foreach (var c in text)
        {
            Emit(c);
        }
    }

    private void AppendChar(char value)
    {
        FlushBytes();
        if (_toSkip > 0)
        {
            _toSkip--;
            return;
        }

        Emit(value);
    }

    private void Emit(char value)
    {
        if (_state.Destination == Destination.FieldInstruction)
        {
            _state.Field?.Instruction.Append(value);
        }
        else if (_state.Destination == Destination.ListMarker)
        {
            _listMarker.Append(value);
        }
        else if (_state.Destination == Destination.Body)
        {
            var link = _state.InResult ? _state.Field?.Target : null;
            _runs.Append(value, new RtfStyle(_state.Bold, _state.Italic, link, Annotation: false)
            {
                Strikethrough = _state.Strikethrough,
                Highlight = _state.Highlight,
            });
        }
    }

    private void EndParagraph()
    {
        var marker = _listMarker.ToString().Trim();
        _listMarker.Clear();
        _paragraphs.Add(new RtfParagraph(_runs.Build()) { ListMarker = marker.Length > 0 ? marker : null, ListLevel = _listLevel, IsRow = _inRow, IsLastRow = _inRow && _isLastRow });
    }

    private int CodePageOf(int charset) => charset switch
    {
        0 => 1252,
        128 => 932,
        129 => 949,
        134 => 936,
        136 => 950,
        161 => 1253,
        162 => 1254,
        163 => 1258,
        177 => 1255,
        178 => 1256,
        186 => 1257,
        204 => 1251,
        222 => 874,
        238 => 1250,
        _ => _ansiCodePage,
    };
}