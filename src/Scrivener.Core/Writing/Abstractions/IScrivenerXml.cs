using System.Xml.Linq;

namespace Scrivener.Core.Writing.Abstractions;

/// <summary>XML laid out like Scrivener's: 4 spaces, LF, no BOM, <c>&amp;quot;</c> in text. Reading and writing without changes gives the same bytes.</summary>
public interface IScrivenerXml
{
    XDocument Load(byte[] content);

    byte[] ToBytes(XDocument xml);

    /// <summary>A date the way Scrivener writes it: <c>2026-12-22 12:10:58 +0100</c>.</summary>
    string FormatDate(DateTimeOffset time);
}