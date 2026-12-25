using Scrivener.Core.Project.Models;

namespace Scrivener.Core.Project.Abstractions;

/// <summary>Parser of the <c>.scrivx</c> file (docs/FORMAT.md, 2).</summary>
public interface IScrivxParser
{
    ScrivxContent Parse(byte[] xml);
}