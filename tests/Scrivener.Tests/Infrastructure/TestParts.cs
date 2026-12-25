using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Rtf.Abstractions;
using Scrivener.Core.Rtf.Services;
using Scrivener.Core.Text.Abstractions;
using Scrivener.Core.Text.Services;
using Scrivener.Core.Writing.Abstractions;
using Scrivener.Core.Writing.Services;

namespace Scrivener.Tests.Infrastructure;

/// <summary>The stateless reading services, built the way the server's container builds them, for tests that need one of them directly.</summary>
internal static class TestParts
{
    public static IRtfDocumentReader Rtf { get; } = new RtfDocumentReader(new CodePages());

    public static ITextStatistics Statistics { get; } = new TextStatistics();

    public static IMarkdownParser Markdown { get; } = new MarkdownParser();

    public static ITextDiff Diff { get; } = new TextDiff();

    public static IRtfWriter Writer { get; } = new RtfWriter(Markdown);

    public static IScrivenerXml Xml { get; } = new ScrivenerXml();

    public static IDocsChecksum Checksum { get; } = new DocsChecksum();

    public static IMarkdownMerge Merge { get; } = new MarkdownMerge(Rtf, Markdown, Diff, Writer);

    public static IIntegrityCheck Integrity { get; } = new IntegrityCheck(Rtf, Statistics, Checksum);

    public static IProjectLoader Loader { get; } = CreateLoader();

    private static ProjectLoader CreateLoader()
    {
        var xml = new XmlLoader();
        var comments = new CommentsParser(Rtf);
        return new ProjectLoader(new ScrivxParser(), new SnapshotIndexParser(xml, comments), Rtf, comments, xml, Statistics);
    }
}