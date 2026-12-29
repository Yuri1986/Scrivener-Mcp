using System.Xml;
using System.Xml.Linq;


namespace Scrivener.Core.Project.Services;

/// <summary>Loads the XML files of a project without resolving anything outside them. The one place that says how XML is read safely.</summary>
public sealed class XmlLoader
{
    public XDocument Load(byte[] xml) => Load(xml, LoadOptions.None);

    /// <summary>Loads XML and keeps its white space, for a file that is written back.</summary>
    public XDocument LoadForEditing(byte[] xml) => Load(xml, LoadOptions.PreserveWhitespace);

    private static XDocument Load(byte[] xml, LoadOptions options)
    {
        ArgumentNullException.ThrowIfNull(xml);

        using var stream = new MemoryStream(xml);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        return XDocument.Load(reader, options);
    }
}