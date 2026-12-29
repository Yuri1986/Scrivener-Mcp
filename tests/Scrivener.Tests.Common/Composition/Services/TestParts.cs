using System.IO.Abstractions;

using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.IO.Services;
using Scrivener.Core.Markdown.Abstractions;
using Scrivener.Core.Markdown.Services;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Rtf.Abstractions;
using Scrivener.Core.Rtf.Services;
using Scrivener.Core.Text.Abstractions;
using Scrivener.Core.Text.Services;
using Scrivener.Core.Writing.Abstractions;
using Scrivener.Core.Writing.Services;
using Scrivener.Wiki.Dialects.Abstractions;
using Scrivener.Wiki.Dialects.Services;
using Scrivener.Wiki.Storage.Abstractions;
using Scrivener.Wiki.Storage.Services;

namespace Scrivener.Tests.Common.Composition.Services;

/// <summary>The stateless reading services, built the way the server's container builds them, for tests that need one of them directly.</summary>
public static class TestParts
{
    /// <summary>The real file system: the tests work on copies in temp folders.</summary>
    public static IFileSystem FileSystem { get; } = new FileSystem();

    public static ISharedFileReader Files { get; } = new SharedFileReader();

    public static ISystemEnvironment Environment { get; } = new SystemEnvironment();

    public static IPathGuard Guard { get; } = new PathGuard(FileSystem, Environment);

    public static IWikiPaths WikiPaths { get; } = new WikiPaths(Guard);

    public static IFileRetry Retry { get; } = new FileRetry(new ThreadPause());

    public static IRtfDocumentReader Rtf { get; } = new RtfDocumentReader(new CodePages());

    public static ITextStatistics Statistics { get; } = new TextStatistics();

    public static IMarkdownParser Markdown { get; } = new MarkdownParser();

    public static ITextDiff Diff { get; } = new TextDiff();

    public static IRtfEncoder Encoder { get; } = new RtfEncoder();

    public static IRtfWriter Writer { get; } = new RtfWriter(Markdown, Encoder);

    public static IRtfTextEditor TextEditor { get; } = new RtfTextEditor(new CodePages(), Rtf, Diff, Encoder);

    public static IRtfStructure Structure { get; } = new RtfStructure(new CodePages());

    public static IXmlLoader XmlLoader { get; } = new XmlLoader();

    public static IScrivenerXml Xml { get; } = new ScrivenerXml(XmlLoader);

    public static IDocsChecksum Checksum { get; } = new DocsChecksum();

    public static IMarkdownMerge Merge { get; } = new MarkdownMerge(Rtf, Markdown, Diff, Writer, new PolishMarkers());

    public static IScrivenerIds Ids { get; } = new ScrivenerIds();

    public static IProjectNames Names { get; } = new ProjectNames();

    public static IIntegrityCheck Integrity { get; } = new IntegrityCheck(Rtf, Statistics, Checksum, Files, FileSystem, Ids);

    public static IProjectLoader Loader { get; } = CreateLoader();

    public static IWikiArticleReader Articles { get; } = new WikiArticleReader(new FrontMatter(), new YamlText());

    public static IWikiDialects Dialects { get; } = CreateDialects();

    /// <summary>The wiki kept in a directory, read in the given dialect.</summary>
    public static IWikiStore Wiki(string root, string dialect = "markdown") => new FileWikiStoreFactory(Articles, Files, WikiPaths, FileSystem).Open(root, Dialects.Named(dialect));

    private static WikiDialects CreateDialects()
    {
        var mask = new CodeMask();
        var replacer = new LinkReplacer();
        var markdown = new MarkdownDialect(mask, replacer, WikiPaths);
        return new WikiDialects(markdown, [markdown, new WikilinksDialect(markdown, mask, replacer, WikiPaths)]);
    }

    private static ProjectLoader CreateLoader()
    {
        var comments = new CommentsParser(Rtf);
        return new ProjectLoader(new ScrivxParser(XmlLoader), new SnapshotIndexParser(XmlLoader, comments), Rtf, comments, XmlLoader, Files, new ThreadPause(), FileSystem, Names, Ids);
    }
}