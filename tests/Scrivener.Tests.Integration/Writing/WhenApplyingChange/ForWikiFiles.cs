using System.Text;

using Scrivener.Core.IO.Services;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Writing.Models;
using Scrivener.Core.Writing.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;
using Scrivener.Tests.Integration.Exchange;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

public sealed class ForWikiFiles : WikiExchangeTestBase
{
    /// <summary>The document “Do usunięcia”, which lies in the trash of the test project.</summary>
    private const string Trashed = "8CB3379D-9975-4589-AA33-43438E5E36B3";

    /// <summary>Even if a tool made a mistake, the policy does not let the manuscript out or allow changing an article's content.</summary>
    [Test]
    [Arguments(WriteOperation.ExportToWiki, TestProject.Scene1, "New.md", "content ść", "outside the manuscript")]
    [Arguments(WriteOperation.ExportToWiki, Trashed, "New.md", "content ść", "outside the manuscript and the trash")]
    [Arguments(WriteOperation.ExportToWiki, null, Ala, "content ść", "may not change the article")]
    [Arguments(WriteOperation.ImportFromWiki, null, Ala, "other content", "may not change the article")]
    [Arguments(WriteOperation.UnlinkFromWiki, null, Ala, null, "does not delete wiki articles")]
    [Arguments(WriteOperation.SetSynopsis, null, "New.md", "content ść", "may not change the article")]
    [Arguments(WriteOperation.CreatePage, null, "New.md", "content ść", "may not change the article")]
    [Arguments(WriteOperation.ExportToWiki, null, "../outside.md", "content ść", "path not allowed")]
    public async Task AreProtectedByPolicy(WriteOperation operation, string? document, string path, string? content, string expected)
    {
        var before = State();
        var id = document ?? Opened.Find("Nowy dokument ą").Id;

        await Refused(expected, () => Writer.Apply(Opened, new ChangeRequest("test", operation, id, "", "", null, null), plan =>
            plan.Write(WikiPaths.Prefix + path, content is null ? null : Encoding.UTF8.GetBytes(content))));
        await Assert.That(State()).IsEquivalentTo(before);
    }

    /// <summary>
    /// Without <c>WikiRoot</c> a change of an article never gets as far as the policy, because its file cannot even be located.
    /// The policy still refuses it by itself, so that it does not depend on that.
    /// </summary>
    [Test]
    public async Task WithoutWikiRoot_ThePolicyItselfRefuses()
    {
        var services = new TestServices(Fixture.WritableOptions());
        var scrivx = services.Get<IScrivxParser>().Parse(File.ReadAllBytes(Fixture.ScrivxPath));

        await Refused("WikiRoot is not configured", () => services.Get<WritePolicy>().Demand(
            WriteOperation.ExportToWiki, Opened.Find("Nowy dokument ą").Id, Path.GetFileName(Fixture.ScrivxPath),
            [new FileChange(WikiPaths.Prefix + "New.md", null, Encoding.UTF8.GetBytes("content ść"))], scrivx, scrivx, (_, _) => false));
    }
}