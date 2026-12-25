using System.Xml.Linq;

namespace Scrivener.Tests.Integration.Writing;

public abstract class SearchIndexTestBase : WritableProjectTestBase
{
    protected string IndexPath => Path.Combine(Fixture.DirectoryPath, "Files", "search.indexes");

    protected XElement? Entry(string id) => XDocument.Load(IndexPath).Descendants("Document").SingleOrDefault(d => (string?)d.Attribute("ID") == id);
}