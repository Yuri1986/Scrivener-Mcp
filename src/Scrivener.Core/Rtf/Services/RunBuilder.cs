using System.Text;

using Scrivener.Core.Rtf.Models;

namespace Scrivener.Core.Rtf.Services;

/// <summary>Joins consecutive characters of the same style.</summary>
internal sealed class RunBuilder
{
    private readonly List<RtfRun> _runs = [];
    private readonly StringBuilder _text = new();
    private RtfStyle _style;

    public int Length => _runs.Count + _text.Length;

    public void Append(char value, RtfStyle valueStyle)
    {
        if (valueStyle != _style)
        {
            Flush();
            _style = valueStyle;
        }

        _text.Append(value);
    }

    public IReadOnlyList<RtfRun> Build()
    {
        Flush();
        RtfRun[] built = [.. _runs];
        _runs.Clear();
        return built;
    }

    private void Flush()
    {
        if (_text.Length > 0)
        {
            _runs.Add(new RtfRun(_text.ToString(), _style));
            _text.Clear();
        }
    }
}