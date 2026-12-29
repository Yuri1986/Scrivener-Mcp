namespace Scrivener.Core.Configuration.Models;

/// <summary>
/// Server configuration: <c>appsettings.json</c> next to the exe and environment variables
/// with the <c>SCRIVENERMCP_</c> prefix (e.g. <c>SCRIVENERMCP_AllowWrites=true</c>).
/// </summary>
public sealed class ServerOptions
{
    /// <summary>Directories in which projects may be searched for and opened. Anything outside them is refused.</summary>
    public IList<string> ProjectRoots { get; init; } = [];

    /// <summary>Whether writes are allowed at all. Off by default.</summary>
    public bool AllowWrites { get; init; }

    /// <summary>
    /// Whether the text of the manuscript may be edited. Off by default, and works only together with <see cref="AllowWrites"/>.
    /// </summary>
    public bool AllowManuscriptEdits { get; init; }

    /// <summary>Title of the binder folder (outside Draft) for new pages from Claude.</summary>
    public string InboxFolderTitle { get; init; } = "Claude Folder";

    /// <summary>Backup directory; empty = the default one in %LOCALAPPDATA%\ScrivenerMcp\backups.</summary>
    public string? BackupDirectory { get; init; }

    /// <summary>Character limit of a response; longer results are paged.</summary>
    public int MaxResultChars { get; init; } = 40_000;

    /// <summary>Wiki directory; the only directory outside the project with access to .md files.</summary>
    public string? WikiRoot { get; init; }

    /// <summary><c>markdown</c> (default) or a dialect name, e.g. <c>wikilinks</c>.</summary>
    public string WikiDialect { get; init; } = "markdown";

    /// <summary>Title of the binder folder (outside Draft) for wiki articles.</summary>
    public string WikiFolderTitle { get; init; } = "Wiki";

    /// <summary>Whether the server checks GitHub for new versions and lets Claude install them. Off by default, and then it makes no network connections.</summary>
    public bool CheckForUpdates { get; init; }

    /// <summary>Which versions to offer: <c>stable</c>, <c>rc</c> (stable ones too) or <c>dev</c> (all).</summary>
    public string UpdateChannel { get; init; } = "stable";

    /// <summary>GitHub token for downloading releases from a private repository. Never show it in logs or tool results.</summary>
    public string? GitHubToken { get; init; }
}