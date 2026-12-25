using System.Xml.Linq;

using Scrivener.Core.Project.Models;
using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Integration.Project;

public abstract class IntegrityCheckTestBase : ProjectTestBase
{
    protected const string Orphan = "0B6A8C1E-7F5B-4C67-9B0E-6B1C0D7F3A11";

    protected IntegrityCheckTestBase() => Fixture.CreateEmptyDataFolders();

    protected IReadOnlyList<IntegrityProblem> Check() => TestParts.Integrity.Run(Fixture.Open());

    protected async Task AssertProblem(ProblemSeverity severity, params string[] fragments)
    {
        var problem = Check().Single();
        await Assert.That(problem.Severity).IsEqualTo(severity);
        foreach (var f in fragments)
        {
            await Assert.That(problem.Message).Contains(f);
        }
    }

    protected void EditBinder(Action<XDocument> edit)
    {
        var xml = XDocument.Load(Fixture.ScrivxPath);
        edit(xml);
        xml.Save(Fixture.ScrivxPath);
    }

    protected static XElement Element(XDocument xml, string id) => xml.Descendants("BinderItem").Single(i => (string?)i.Attribute("UUID") == id);
}