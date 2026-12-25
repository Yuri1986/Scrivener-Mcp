using Scrivener.Core.Project.Models;

namespace Scrivener.Core.Project.Abstractions;

/// <summary>Parser of the <c>index.xml</c> file from a document's snapshot directory.</summary>
public interface ISnapshotIndexParser
{
    SnapshotEntry[] Parse(byte[] xml);
}