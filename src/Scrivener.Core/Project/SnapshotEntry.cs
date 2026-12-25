using Scrivener.Core.Rtf;

namespace Scrivener.Core.Project;

internal sealed record SnapshotEntry(string Stamp, string Title, IReadOnlyDictionary<string, DocumentComment> Comments);