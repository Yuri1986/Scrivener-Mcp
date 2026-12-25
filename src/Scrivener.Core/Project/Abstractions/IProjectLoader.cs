using Scrivener.Core.Project.Services;

namespace Scrivener.Core.Project.Abstractions;

/// <summary>Opens a <c>.scriv</c> project for reading.</summary>
public interface IProjectLoader
{
    ScrivenerProject Open(string directory);
}