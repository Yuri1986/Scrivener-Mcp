namespace Scrivener.Core.Project.Models;

/// <summary>What a document must have to be found by its metadata. A <c>null</c> condition is not checked.</summary>
/// <param name="Label">Label name.</param>
/// <param name="Status">Status name.</param>
/// <param name="Keyword">Keyword.</param>
/// <param name="CustomField">Name of a custom field; without <paramref name="CustomValue"/> the field has any value.</param>
/// <param name="CustomValue">Value of the custom field.</param>
public sealed record MetadataConditions(string? Label, string? Status, string? Keyword, string? CustomField, string? CustomValue);