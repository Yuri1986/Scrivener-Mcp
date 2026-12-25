namespace Scrivener.Core.Writing.Models;

/// <summary>Result of an operation. <see cref="Entry"/> is <c>null</c> when the project was already in the requested state.</summary>
public sealed record EditResult(string Document, string Field, string Before, string After, ChangeEntry? Entry, IReadOnlyList<string> CreatedKeywords);