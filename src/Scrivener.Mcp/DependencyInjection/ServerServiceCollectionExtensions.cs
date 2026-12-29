
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Scrivener.Core.Configuration.Models;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.IO.Services;
using Scrivener.Core.Markdown.Services;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Rtf.Services;
using Scrivener.Core.Text.Abstractions;
using Scrivener.Core.Text.Services;
using Scrivener.Core.Writing.Services;
using Scrivener.Mcp.Hosting.Services;
using Scrivener.Wiki.Dialects.Abstractions;
using Scrivener.Wiki.Dialects.Services;
using Scrivener.Wiki.Exchange.Services;
using Scrivener.Wiki.Storage.Abstractions;
using Scrivener.Wiki.Storage.Services;
using Scrivener.Wiki.Synchronization.Services;

namespace Scrivener.Mcp.DependencyInjection;

/// <summary>Registrations of the services that every start of the server needs. The update services have their own class.</summary>
internal static class ServerServiceCollectionExtensions
{
    public static IServiceCollection AddScrivenerServices(this IServiceCollection services, StartupServices startup)
    {
        ArgumentNullException.ThrowIfNull(startup);

        services.AddSingleton(startup.FileSystem);
        services.AddSingleton(startup.Environment);
        services.AddSingleton(startup.FileReader);
        services.AddSingleton(startup.Pause);
        services.AddSingleton(startup.Retry);
        services.AddSingleton(sp => sp.GetRequiredService<IOptions<ServerOptions>>().Value);
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IScrivenerProcessDetector, ScrivenerProcessDetector>();
        services.AddSingleton<ProjectAccess>();
        services.AddSingleton<ProjectState>();
        services.AddSingleton<CodePages>();
        services.AddSingleton<RtfDocumentReader>();
        services.AddSingleton<RtfStructure>();
        services.AddSingleton<RtfEncoder>();
        services.AddSingleton<RtfTextEditor>();
        services.AddSingleton<TextStatistics>();
        services.AddSingleton<IPathGuard, PathGuard>();
        services.AddSingleton<WikiPaths>();
        services.AddSingleton<ToolRefusals>();
        services.AddSingleton<IFrontMatter, FrontMatter>();
        services.AddSingleton<IYamlText, YamlText>();
        services.AddSingleton<IWikiArticleReader, WikiArticleReader>();
        services.AddSingleton<IWikiStoreFactory, FileWikiStoreFactory>();
        services.AddSingleton<WikiCatalog>();
        services.AddSingleton<CodeMask>();
        services.AddSingleton<LinkReplacer>();
        services.AddSingleton<MarkdownDialect>();
        services.AddSingleton<IWikiDialect>(provider => provider.GetRequiredService<MarkdownDialect>());
        services.AddSingleton<IWikiDialect, WikilinksDialect>();
        services.AddSingleton<WikiDialects>();
        services.AddSingleton<PolishMarkers>();
        services.AddSingleton<MarkdownParser>();
        services.AddSingleton<TextDiff>();
        services.AddSingleton<RtfWriter>();
        services.AddSingleton<ScrivenerXml>();
        services.AddSingleton<DocsChecksum>();
        services.AddSingleton<MarkdownMerge>();
        services.AddSingleton<XmlLoader>();
        services.AddSingleton<CommentsParser>();
        services.AddSingleton<ScrivxParser>();
        services.AddSingleton<SnapshotIndexParser>();
        services.AddSingleton<ScrivenerIds>();
        services.AddSingleton<ProjectNames>();
        services.AddSingleton<ProjectLoader>();
        services.AddSingleton<IntegrityCheck>();
        services.AddSingleton<DocumentTexts>();
        services.AddSingleton<BinderTexts>();
        services.AddSingleton<SnapshotTexts>();
        services.AddSingleton<ProjectSearch>();
        services.AddSingleton<MetadataQuery>();
        services.AddSingleton<OutlineExport>();
        services.AddSingleton<Pager>();
        services.AddSingleton<ProjectSession>();
        services.AddSingleton<WikiSession>();
        services.AddSingleton<WikiReminder>();
        services.AddSingleton<IFileWriter, AtomicFileWriter>();
        services.AddSingleton<IDurableFiles, DurableFiles>();
        services.AddSingleton<SearchIndex>();
        services.AddSingleton<WritePolicy>();
        services.AddSingleton<ChangeFiles>();
        services.AddSingleton<ChangeStoreFactory>();
        services.AddSingleton<ChangeRecovery>();
        services.AddSingleton<ChangeCommitter>();
        services.AddSingleton<ChangeHistory>();
        services.AddSingleton<ProjectWriter>();
        services.AddSingleton<EditText>();
        services.AddSingleton<EditPlans>();
        services.AddSingleton<RtfTemplates>();
        services.AddSingleton<PageWriter>();
        services.AddSingleton<ArticleStates>();
        services.AddSingleton<ProjectEditor>();
        services.AddSingleton<PageEditor>();
        services.AddSingleton<ManuscriptEditor>();
        services.AddSingleton<ArticleEditor>();
        services.AddSingleton<WikiExchange>();
        services.AddSingleton<ArticleDifferences>();
        services.AddSingleton<WikiLinks>();
        services.AddSingleton<ArticleFromDocument>();
        services.AddSingleton<WikiSync>();

        return services;
    }
}