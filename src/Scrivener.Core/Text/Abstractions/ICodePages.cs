using System.Text;

namespace Scrivener.Core.Text.Abstractions;

/// <summary>Windows code pages, which RTF files use.</summary>
public interface ICodePages
{
    /// <summary>Returns the encoding of a code page (e.g. from <c>\ansicpg1250</c>).</summary>
    Encoding EncodingOf(int codePage);
}