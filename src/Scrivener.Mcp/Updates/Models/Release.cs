namespace Scrivener.Mcp.Updates.Models;

/// <summary>A release with its package and checksums. Releases without them are skipped.</summary>
internal sealed record Release(ReleaseVersion Version, string Url, string Notes, ReleaseAsset Package, ReleaseAsset Checksums);