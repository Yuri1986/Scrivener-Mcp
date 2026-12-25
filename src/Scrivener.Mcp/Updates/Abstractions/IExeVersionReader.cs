namespace Scrivener.Mcp.Updates.Abstractions;

/// <summary>Reads the product version from the bytes of an exe.</summary>
internal interface IExeVersionReader
{
    /// <summary>The version text, or <c>null</c> when the file is not an exe or has no version.</summary>
    string? Read(string path);
}