using System.Globalization;
using System.Text;
using Scrivener.Core.Text;

namespace Scrivener.Core.Rtf;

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

    private record struct State(Destination Destination, bool Bold, bool Italic, int Font, int UnicodeSkip, Field? Field, bool InResult);

    private readonly Stack<State> stack = new();
    private readonly Dictionary<int, int> fontCodePages = [];
    private readonly List<RtfParagraph> paragraphs = [];
    private readonly RunBuilder runs = new();
    private readonly StringBuilder listMarker = new();
    private readonly List<byte> pendingBytes = [];
    private int listLevel;
    private bool inRow;
    private bool isLastRow;
    private State state = new(Destination.Body, false, false, 0, 1, null, false);
    private int ansiCodePage = 1252;
    private int toSkip;
    private bool ignorable;

    private RtfReader() { }

    public static IReadOnlyList<RtfParagraph> Read(ReadOnlySpan<byte> rtf)
    {
        if (!rtf.StartsWith("{\\rtf"u8))
        {
            throw new InvalidDataException("The file does not start with an RTF header.");
        }

        var reader = new RtfReader();
        reader.Run(rtf);
        return reader.paragraphs;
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
                    toSkip = 0;
                    ignorable = false;
                    stack.Push(state);
                    break;
                case '}':
                    FlushBytes();
                    toSkip = 0;
                    ignorable = false;
                    if (stack.Count == 0)
                    {
                        throw new InvalidDataException("Unbalanced brace in the RTF.");
                    }

                    state = stack.Pop();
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
        if (stack.Count != 0)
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
                    ignorable = true;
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
        var isIgnorable = ignorable;
        ignorable = false;
        var on = parameter != 0;
        switch (word)
        {
            case "u" when parameter is { } code:
                toSkip = 0;
                AppendChar(unchecked((char)code));
                toSkip = state.UnicodeSkip;
                break;
            case "uc":
                state.UnicodeSkip = parameter ?? 1;
                break;
            case "ansicpg":
                ansiCodePage = parameter ?? 1252;
                break;
            case "b":
                state.Bold = on;
                break;
            case "i":
                state.Italic = on;
                break;
            case "plain":
                state.Bold = state.Italic = false;
                break;
            case "f":
                state.Font = parameter ?? 0;
                break;
            case "fcharset" when state.Destination == Destination.FontTable:
                fontCodePages[state.Font] = CodePageOf(parameter ?? 0);
                break;
            case "trowd" when state.Destination == Destination.Body:
                // The row definition is repeated after the cells, already inside the row.
                if (!inRow)
                {
                    if (runs.Length > 0)
                    {
                        EndParagraph();
                    }

                    inRow = true;
                    isLastRow = false;
                }

                break;
            case "lastrow":
                isLastRow = true;
                break;
            case "row" when state.Destination == Destination.Body:
                EndParagraph();
                inRow = false;
                break;
            case "par" when inRow:
                AppendChar(' ');
                break;
            case "par" or "sect" or "page":
                if (state.Destination == Destination.Body)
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
                AppendChar(inRow ? ' ' : '\t');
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
                state.Field = new Field();
                state.InResult = false;
                break;
            case "fldinst":
                state.Destination = Destination.FieldInstruction;
                break;
            case "fldrslt":
                state.InResult = true;
                break;
            case "listtext":
                state.Destination = Destination.ListMarker;
                break;
            case "ilvl":
                listLevel = parameter ?? 0;
                break;
            case "fonttbl":
                state.Destination = Destination.FontTable;
                break;
            case "pict":
                if (state.Destination == Destination.Body)
                {
                    FlushBytes();
                    runs.Append(RtfDocument.ImageCharacter, default);
                }

                state.Destination = Destination.Skip;
                break;
            case "shppict":
                // A starred group, but with an image inside. Its nonshppict counterpart is the same image a second time.
                break;
            case "colortbl" or "stylesheet" or "info" or "nonshppict" or "header" or "footer" or "listtable" or "listoverridetable":
                state.Destination = Destination.Skip;
                break;
            default:
                if (isIgnorable)
                {
                    state.Destination = Destination.Skip;
                }

                break;
        }
    }

    private void AppendByte(byte value)
    {
        if (toSkip > 0)
        {
            toSkip--;
            return;
        }

        pendingBytes.Add(value);
    }

    private void FlushBytes()
    {
        if (pendingBytes.Count == 0)
        {
            return;
        }

        var codePage = fontCodePages.GetValueOrDefault(state.Font, ansiCodePage);
        var text = EncodingSetup.GetCodePage(codePage).GetString([.. pendingBytes]);
        pendingBytes.Clear();
        foreach (var c in text)
        {
            Emit(c);
        }
    }

    private void AppendChar(char value)
    {
        FlushBytes();
        if (toSkip > 0)
        {
            toSkip--;
            return;
        }

        Emit(value);
    }

    private void Emit(char value)
    {
        if (state.Destination == Destination.FieldInstruction)
        {
            state.Field?.Instruction.Append(value);
        }
        else if (state.Destination == Destination.ListMarker)
        {
            listMarker.Append(value);
        }
        else if (state.Destination == Destination.Body)
        {
            var link = state.InResult ? state.Field?.Target : null;
            runs.Append(value, new RtfStyle(state.Bold, state.Italic, link, Annotation: false));
        }
    }

    private void EndParagraph()
    {
        var marker = listMarker.ToString().Trim();
        listMarker.Clear();
        paragraphs.Add(new RtfParagraph(runs.Build()) { ListMarker = marker.Length > 0 ? marker : null, ListLevel = listLevel, IsRow = inRow, IsLastRow = inRow && isLastRow });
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
        _ => ansiCodePage,
    };
}
