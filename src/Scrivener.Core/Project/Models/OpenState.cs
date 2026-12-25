namespace Scrivener.Core.Project.Models;

public enum OpenState
{
    Closed,

    /// <summary>Scrivener is running, but this project has no lock file.</summary>
    ScrivenerRunning,

    /// <summary>
    /// <c>Files/user.lock</c> exists, but Scrivener is not running here: it is left over from a crash or the project is open on another computer.
    /// </summary>
    Locked,

    /// <summary><c>Files/user.lock</c> exists and Scrivener is running.</summary>
    Open,
}