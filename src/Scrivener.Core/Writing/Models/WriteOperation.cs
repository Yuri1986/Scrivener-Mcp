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

    /// <summary>Not written any more; the name stays readable in the journals of versions up to 1.0.0-rc.2.</summary>
    SaveWikiConflict,

    /// <summary>Writes one common version to both sides, from the author's choice for each difference.</summary>
    ResolveDifferences,
    UnlinkFromWiki,

    /// <summary>The only operation that may change the text of the manuscript, and only with a setting of its own.</summary>
    EditManuscript,
}