namespace Scrivener.Mcp.Updates.Abstractions;

internal interface IAssemblyPreloader
{
    /// <summary>
    /// Loads all libraries of the server. The exe contains them, and .NET loads them on first use by opening the file by name.
    /// After the swap another file has that name, and the running server used to crash, possibly in the middle of a write.
    /// </summary>
    void Preload();
}