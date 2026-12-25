using Scrivener.Core.Rtf.Models;

namespace Scrivener.Core.Project.Models;

internal sealed record SnapshotEntry(string Stamp, string Title, IReadOnlyDictionary<string, DocumentComment> Comments);