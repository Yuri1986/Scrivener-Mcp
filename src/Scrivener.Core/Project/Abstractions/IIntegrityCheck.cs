using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;

namespace Scrivener.Core.Project.Abstractions;

/// <summary>Project integrity scan. It changes and repairs nothing.</summary>
public interface IIntegrityCheck
{
    IReadOnlyList<IntegrityProblem> Run(ScrivenerProject project);
}