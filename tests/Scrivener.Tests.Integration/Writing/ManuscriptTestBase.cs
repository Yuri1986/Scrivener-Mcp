using System.Text;

using Scrivener.Core.Configuration.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing;

public abstract class ManuscriptTestBase : SearchIndexTestBase
{
    /// <summary>A sentence of Scena 1 with italics, bold and an underlined word, next to a link and a footnote.</summary>
    protected const string Passage = "Ala wypłynęła żółtą łodzią z Przystani Żółw";

    protected ManuscriptTestBase()
    {
        Allowed = new TestServices(Fixture.ManuscriptOptions());
        Manuscript = Allowed.Get<ManuscriptEditor>();
    }

    protected TestServices Allowed { get; }

    protected ManuscriptEditor Manuscript { get; }

    protected static ManuscriptEditor EditorWith(ServerOptions options) => new TestServices(options).Get<ManuscriptEditor>();

    protected string Rtf(string id) => File.ReadAllText(Fixture.DataFile(id, "content.rtf"), Encoding.Latin1);

    protected ScrivenerProject Reopened() => Fixture.Open();

    protected string TextOf(string id) => Reopened().ReadContent(Reopened().Find(id)).PlainText;

    protected static string Scene => TestProject.Scene1;
}