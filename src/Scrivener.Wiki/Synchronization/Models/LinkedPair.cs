using Scrivener.Core.Project.Models;
using Scrivener.Core.Writing.Models;
using Scrivener.Wiki.Storage.Models;

namespace Scrivener.Wiki.Synchronization.Models;

/// <summary>A document and its article whose link holds on both sides, with the state of their last exchange.</summary>
public sealed record LinkedPair(LinkStatus Status, BinderItem Item, WikiArticle Article, WikiState Last);
