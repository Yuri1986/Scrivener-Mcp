using Scrivener.Core.Project.Models;

namespace Scrivener.Core.Project.Abstractions;

/// <summary>Project integrity scan. It changes and repairs nothing.</summary>
public interface IIntegrityCheck
{
    IReadOnlyList<IntegrityProblem> Run(ScrivenerProject project);
}