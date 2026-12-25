using System.Text;

using Scrivener.Core.IO.Services;
using Scrivener.Core.Writing.Models;
using Scrivener.Tests.Common.Project.Services;
using Scrivener.Tests.Integration.Exchange;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

public sealed class ForWikiFiles : WikiExchangeTestBase
{
    /// <summary>Even if a tool made a mistake, the policy does not let the manuscript out or allow changing an article's content.</summary>
    [Test]
    [Arguments(WriteOperation.ExportToWiki, TestProject.Scene1, "New.md", "content ść", "outside the manuscript")]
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
}