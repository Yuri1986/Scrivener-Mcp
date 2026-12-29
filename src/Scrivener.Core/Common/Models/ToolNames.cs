namespace Scrivener.Core.Common.Models;

/// <summary>
/// The names under which the server offers its operations. The change journal records them and messages mention them,
/// so they have one home here, and the MCP tools take their names from it.
/// </summary>
public static class ToolNames
{
    public const string AddKeywords = "add_keywords";

    public const string AppendNote = "append_note";

    public const string CompareSnapshot = "compare_snapshot";

    public const string CreatePage = "create_page";

    public const string EditManuscript = "edit_manuscript";

    public const string ExportOutline = "export_outline";

    public const string ExportToWiki = "export_to_wiki";

    public const string FindMentions = "find_mentions";

    public const string FindProjects = "find_projects";

    public const string GetBinder = "get_binder";

    public const string GetMetadata = "get_metadata";

    public const string ImportFromWiki = "import_from_wiki";

    public const string InstallUpdate = "install_update";

    public const string LinkStatus = "link_status";

    public const string ListMetadataDefinitions = "list_metadata_definitions";

    public const string ListSnapshots = "list_snapshots";

    public const string OpenProject = "open_project";

    public const string ProjectOverview = "project_overview";

    public const string PullFromWiki = "pull_from_wiki";

    public const string PushToWiki = "push_to_wiki";

    public const string QueryByMetadata = "query_by_metadata";

    public const string ReadDocument = "read_document";

    public const string ReadFolder = "read_folder";

    public const string ReadSnapshot = "read_snapshot";

    public const string RemoveKeywords = "remove_keywords";

    public const string ResolveDifferences = "resolve_differences";

    public const string Search = "search";

    public const string ServerStatus = "server_status";

    public const string SetCustomMetadata = "set_custom_metadata";

    public const string SetLabel = "set_label";

    public const string SetStatus = "set_status";

    public const string SetSynopsis = "set_synopsis";

    public const string UndoLastChange = "undo_last_change";

    public const string Unlink = "unlink";

    public const string UpdatePage = "update_page";

    public const string VerifyIntegrity = "verify_integrity";

    public const string WikiList = "wiki_list";

    public const string WikiRead = "wiki_read";

    public const string WikiSearch = "wiki_search";

    public const string WordCounts = "word_counts";
}
