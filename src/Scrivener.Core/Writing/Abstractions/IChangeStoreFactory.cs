using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Services;

namespace Scrivener.Core.Writing.Abstractions;

public interface IChangeStoreFactory
{
    /// <summary>The backups and the journal of a project. A backup directory inside the project or the wiki is refused.</summary>
    ChangeStore Open(ScrivenerProject project);
}