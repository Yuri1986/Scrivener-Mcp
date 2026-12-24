namespace Scrivener.Core.Writing;

/// <summary>
/// Change of one file. The path uses <c>/</c> and is relative to the <c>.scriv</c> folder or, when it starts with
/// <see cref="IO.WikiPaths.Prefix"/>, to the wiki directory.
/// <c>null</c> as content means that the file does not exist.
/// </summary>
public sealed record FileChange(string Path, byte[]? Before, byte[]? After);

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
