namespace Scrivener.Mcp.Updates.Models;

/// <summary>Kind of release. The order matters: with the same X.Y.Z, a higher kind is a newer version.</summary>
internal enum ReleaseKind
{
    Local,
    Dev,
    Rc,
    Stable,
}