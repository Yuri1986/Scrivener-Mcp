using System.IO.Abstractions;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Scrivener.Core.Configuration.Models;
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
using Scrivener.Mcp.Hosting.Abstractions;
using Scrivener.Mcp.Hosting.Services;
using Scrivener.Wiki.Dialects.Abstractions;
using Scrivener.Wiki.Dialects.Services;
using Scrivener.Wiki.Exchange.Services;
using Scrivener.Wiki.Storage.Abstractions;
using Scrivener.Wiki.Storage.Services;
using Scrivener.Wiki.Synchronization.Abstractions;
using Scrivener.Wiki.Synchronization.Services;

namespace Scrivener.Mcp.DependencyInjection;

/// <summary>Registrations of the services that every start of the server needs. The update services are registered in Program, only with CheckForUpdates=true.</summary>
internal static class ServerServiceCollectionExtensions
{
    public static IServiceCollection AddScrivenerServices(this IServiceCollection services)
    {
        services.AddSingleton(sp => sp.GetRequiredService<IOptions<ServerOptions>>().Value);
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IScrivenerProcessDetector, ScrivenerProcessDetector>();
        services.AddSingleton<ProjectAccess>();
        services.AddSingleton<ProjectState>();
        services.AddSingleton<ICodePages, CodePages>();
        services.AddSingleton<IRtfDocumentReader, RtfDocumentReader>();
        services.AddSingleton<IRtfStructure, RtfStructure>();
        services.AddSingleton<IRtfEncoder, RtfEncoder>();
        services.AddSingleton<IRtfTextEditor, RtfTextEditor>();
        services.AddSingleton<ITextStatistics, TextStatistics>();
        services.AddSingleton<IFileSystem, FileSystem>();
        services.AddSingleton<ISystemEnvironment, SystemEnvironment>();
        services.AddSingleton<ISharedFileReader, SharedFileReader>();
        services.AddSingleton<IPathGuard, PathGuard>();
        services.AddSingleton<IWikiPaths, WikiPaths>();
        services.AddSingleton<IPause, ThreadPause>();
        services.AddSingleton<IFileRetry, FileRetry>();
        services.AddSingleton<ToolRefusals>();
        services.AddSingleton<IFrontMatter, FrontMatter>();
        services.AddSingleton<IYamlText, YamlText>();
        services.AddSingleton<IWikiArticleReader, WikiArticleReader>();
        services.AddSingleton<IWikiStoreFactory, FileWikiStoreFactory>();
        services.AddSingleton<IWikiCatalog, WikiCatalog>();
        services.AddSingleton<ICodeMask, CodeMask>();
        services.AddSingleton<ILinkReplacer, LinkReplacer>();
        services.AddSingleton<MarkdownDialect>();
        services.AddSingleton<IWikiDialect>(provider => provider.GetRequiredService<MarkdownDialect>());
        services.AddSingleton<IWikiDialect, WikilinksDialect>();
        services.AddSingleton<IWikiDialects, WikiDialects>();
        services.AddSingleton<IPolishMarkers, PolishMarkers>();
        services.AddSingleton<IMarkdownParser, MarkdownParser>();
        services.AddSingleton<ITextDiff, TextDiff>();
        services.AddSingleton<IRtfWriter, RtfWriter>();
        services.AddSingleton<IScrivenerXml, ScrivenerXml>();
        services.AddSingleton<IDocsChecksum, DocsChecksum>();
        services.AddSingleton<IMarkdownMerge, MarkdownMerge>();
        services.AddSingleton<IXmlLoader, XmlLoader>();
        services.AddSingleton<ICommentsParser, CommentsParser>();
        services.AddSingleton<IScrivxParser, ScrivxParser>();
        services.AddSingleton<ISnapshotIndexParser, SnapshotIndexParser>();
        services.AddSingleton<IScrivenerIds, ScrivenerIds>();
        services.AddSingleton<IProjectNames, ProjectNames>();
        services.AddSingleton<IProjectLoader, ProjectLoader>();
        services.AddSingleton<IIntegrityCheck, IntegrityCheck>();
        services.AddSingleton<IDocumentTexts, DocumentTexts>();
        services.AddSingleton<IBinderTexts, BinderTexts>();
        services.AddSingleton<ISnapshotTexts, SnapshotTexts>();
        services.AddSingleton<IProjectSearch, ProjectSearch>();
        services.AddSingleton<MetadataQuery>();
        services.AddSingleton<IOutlineExport, OutlineExport>();
        services.AddSingleton<IPager, Pager>();
        services.AddSingleton<ProjectSession>();
        services.AddSingleton<WikiSession>();
        services.AddSingleton<WikiReminder>();
        services.AddSingleton<IFileWriter, AtomicFileWriter>();
        services.AddSingleton<IDurableFiles, DurableFiles>();
        services.AddSingleton<ISearchIndex, SearchIndex>();
        services.AddSingleton<WritePolicy>();
        services.AddSingleton<IChangeFiles, ChangeFiles>();
        services.AddSingleton<IChangeStoreFactory, ChangeStoreFactory>();
        services.AddSingleton<ChangeRecovery>();
        services.AddSingleton<ChangeCommitter>();
        services.AddSingleton<ChangeHistory>();
        services.AddSingleton<ProjectWriter>();
        services.AddSingleton<IEditText, EditText>();
        services.AddSingleton<IEditPlans, EditPlans>();
        services.AddSingleton<RtfTemplates>();
        services.AddSingleton<IPageWriter, PageWriter>();
        services.AddSingleton<IArticleStates, ArticleStates>();
        services.AddSingleton<ProjectEditor>();
        services.AddSingleton<PageEditor>();
        services.AddSingleton<ManuscriptEditor>();
        services.AddSingleton<ArticleEditor>();
        services.AddSingleton<WikiExchange>();
        services.AddSingleton<IArticleDifferences, ArticleDifferences>();
        services.AddSingleton<WikiLinks>();
        services.AddSingleton<ArticleFromDocument>();
        services.AddSingleton<WikiSync>();

        return services;
    }
}