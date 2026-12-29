using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;

namespace Scrivener.Core.Project.Abstractions;

/// <summary>The outline as a table: structure, synopses, metadata and word counts.</summary>
public interface IOutlineExport
{
    /// <summary>Reads the name of a format; an unknown one is refused.</summary>
    OutlineFormat Format(string name);

    string Export(ScrivenerProject project, OutlineFormat format, string? scope);
}