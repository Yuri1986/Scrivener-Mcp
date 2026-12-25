using System.Text.Json.Serialization;

namespace Scrivener.Mcp.Updates.Models;

internal sealed record ReleaseAsset(
    [property: JsonPropertyName("id")] long Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("size")] long Size);