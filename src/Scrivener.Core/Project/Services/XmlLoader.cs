using System.Xml;
using System.Xml.Linq;

using Scrivener.Core.Project.Abstractions;

namespace Scrivener.Core.Project.Services;

public sealed class XmlLoader : IXmlLoader
{
    public XDocument Load(byte[] xml)
    {
        using var stream = new MemoryStream(xml);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        return XDocument.Load(reader);
    }
}