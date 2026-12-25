using Scrivener.Core.Writing.Services;

namespace Scrivener.Core.Writing.Models;

/// <summary>Operations that <see cref="WritePolicy"/> can allow. What is not here, the server does not do.</summary>
public enum WriteOperation
{
    SetSynopsis,
    AppendNote,
    SetMetadata,
    CreatePage,
    UpdatePage,
    ImportFromWiki,
    PullFromWiki,
    ExportToWiki,
    PushToWiki,
    SaveWikiConflict,
    UnlinkFromWiki,
}