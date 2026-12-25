using Scrivener.Core.Text.Abstractions;
using Scrivener.Wiki.Storage.Abstractions;

namespace Scrivener.Wiki.Storage.Models;

/// <summary>The services an article changes its own text with.</summary>
public sealed record WikiArticleParts(IWikiArticleReader Reader, IFrontMatter FrontMatter, IYamlText Yaml);