using System.Xml.Linq;

namespace Scrivener.Core.Project.Abstractions;

/// <summary>Loads the XML files of a project without resolving anything outside them.</summary>
public interface IXmlLoader
{
    XDocument Load(byte[] xml);
}