using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Rtf.Abstractions;
using Scrivener.Core.Rtf.Services;
using Scrivener.Core.Text.Abstractions;
using Scrivener.Core.Text.Services;

namespace Scrivener.Tests.Infrastructure;

/// <summary>The stateless reading services, built the way the server's container builds them, for tests that need one of them directly.</summary>
internal static class TestParts
{
    public static IRtfDocumentReader Rtf { get; } = new RtfDocumentReader(new CodePages());

    public static ITextStatistics Statistics { get; } = new TextStatistics();

    public static IMarkdownMerge Merge { get; } = new MarkdownMerge(Rtf);

    public static IIntegrityCheck Integrity { get; } = new IntegrityCheck(Rtf, Statistics);

    public static IProjectLoader Loader { get; } = CreateLoader();

    private static ProjectLoader CreateLoader()
    {
        var xml = new XmlLoader();
        var comments = new CommentsParser(Rtf);
        return new ProjectLoader(new ScrivxParser(), new SnapshotIndexParser(xml, comments), Rtf, comments, xml, Statistics);
    }
}