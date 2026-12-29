using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Services;


namespace Scrivener.Mcp.Hosting.Services;

/// <summary>The current project. One per server process.</summary>
public sealed class ProjectSession
{
    private readonly ProjectAccess _access;
    private readonly IProjectLoader _loader;
    private volatile ScrivenerProject? _current;

    public ProjectSession(ProjectAccess access, IProjectLoader loader)
    {
        ArgumentNullException.ThrowIfNull(access);
        ArgumentNullException.ThrowIfNull(loader);

        _access = access;
        _loader = loader;
    }

    public ScrivenerProject? Current => _current;

    public ScrivenerProject Open(string path) => _current = _loader.Open(_access.Authorize(path));

    /// <summary>
    /// Runs an operation on the current project. When none is open and ProjectRoots contains exactly one, opens it.
    /// </summary>
    public T Use<T>(Func<ScrivenerProject, T> operation) => operation(_current ?? OpenOnly());

    private ScrivenerProject OpenOnly()
    {
        var projects = _access.FindProjects();
        return projects.Count == 1
            ? Open(projects[0])
            : throw new ScrivenerException($"No project is open (found: {projects.Count}). Use find_projects, then open_project.");
    }
}