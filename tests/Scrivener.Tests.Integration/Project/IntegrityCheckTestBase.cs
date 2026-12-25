using System.Xml.Linq;

using Scrivener.Core.Project.Models;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project;

public abstract class IntegrityCheckTestBase : IDisposable
{
    protected const string Orphan = "0B6A8C1E-7F5B-4C67-9B0E-6B1C0D7F3A11";

    protected TestProject Fixture { get; } = new();

    protected IntegrityCheckTestBase()
    {
        // Git does not store the empty directories that Scrivener creates for empty documents.
        foreach (var item in Fixture.Open().ItemsWithTrash().Where(i => i.Parent is not null))
        {
            Directory.CreateDirectory(Fixture.DataFile(item.Id, ""));
        }
    }

    public void Dispose()
    {
        Fixture.Dispose();
        GC.SuppressFinalize(this);
    }

    protected IReadOnlyList<IntegrityProblem> Check() => TestParts.Integrity.Run(Fixture.Open());

    protected void AssertProblem(ProblemSeverity severity, params string[] fragments)
    {
        var problem = Assert.Single(Check());
        Assert.Equal(severity, problem.Severity);
        Assert.All(fragments, f => Assert.Contains(f, problem.Message, StringComparison.Ordinal));
    }

    protected void EditBinder(Action<XDocument> edit)
    {
        var xml = XDocument.Load(Fixture.ScrivxPath);
        edit(xml);
        xml.Save(Fixture.ScrivxPath);
    }

    protected static XElement Element(XDocument xml, string id) => xml.Descendants("BinderItem").Single(i => (string?)i.Attribute("UUID") == id);
}