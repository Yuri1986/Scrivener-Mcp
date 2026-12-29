using System.Xml.Linq;

namespace Scrivener.Core.Project.Abstractions;

/// <summary>Loads the XML files of a project without resolving anything outside them. The one place that says how XML is read safely.</summary>
public interface IXmlLoader
{
    XDocument Load(byte[] xml);

    /// <summary>Loads XML and keeps its white space, for a file that is written back.</summary>
    XDocument LoadForEditing(byte[] xml);
}