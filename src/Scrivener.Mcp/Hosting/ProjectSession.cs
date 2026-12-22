using ModelContextProtocol;
using Scrivener.Core;
using Scrivener.Core.Project;

namespace Scrivener.Mcp.Hosting;

/// <summary>Bieżący projekt. Jeden na proces serwera.</summary>
public sealed class ProjectSession(ProjectAccess access)
{
    private volatile ScrivenerProject? current;

    public ScrivenerProject? Current => current;

    public ScrivenerProject Open(string path) => current = ScrivenerProject.Open(access.Authorize(path));

    /// <summary>
    /// Wykonuje operację na bieżącym projekcie. Gdy żaden nie jest otwarty, a w ProjectRoots jest dokładnie jeden, otwiera go.
    /// </summary>
    public T Use<T>(Func<ScrivenerProject, T> operation) => Guard(() => operation(current ?? OpenOnly()));

    /// <summary>Zamienia znane błędy na komunikaty widoczne dla Claude. SDK ukrywa treść pozostałych wyjątków.</summary>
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
            : throw new ScrivenerException($"Nie otwarto projektu (znalezionych: {projects.Count}). Użyj find_projects, a potem open_project.");
    }
}
