using ModelContextProtocol;
using Scrivener.Core;
using Scrivener.Core.Project;

namespace Scrivener.Mcp.Hosting;

/// <summary>The current project. One per server process.</summary>
public sealed class ProjectSession(ProjectAccess access)
{
    private volatile ScrivenerProject? current;

    public ScrivenerProject? Current => current;

    public ScrivenerProject Open(string path) => current = ScrivenerProject.Open(access.Authorize(path));

    /// <summary>
    /// Runs an operation on the current project. When none is open and ProjectRoots contains exactly one, opens it.
    /// </summary>
    public T Use<T>(Func<ScrivenerProject, T> operation) => Guard(() => operation(current ?? OpenOnly()));

    /// <summary>Turns known errors into messages visible to Claude. The SDK hides the text of other exceptions.</summary>
    public static T Guard<T>(Func<T> operation)
    {
        try
        {
            return operation();
        }
        catch (Exception e) when (e is ScrivenerException or IOException or UnauthorizedAccessException or ArgumentException)
        {
            throw new McpException(e.Message, e);
        }
    }

    private ScrivenerProject OpenOnly()
    {
        var projects = access.FindProjects();
        return projects.Count == 1
            ? Open(projects[0])
            : throw new ScrivenerException($"No project is open (found: {projects.Count}). Use find_projects, then open_project.");
    }
}
