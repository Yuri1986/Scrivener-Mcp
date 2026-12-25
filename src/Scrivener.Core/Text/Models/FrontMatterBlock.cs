namespace Scrivener.Core.Text.Models;

/// <summary>The front matter found at the start of a text.</summary>
/// <param name="Length">Length of the block between the <c>---</c> lines, including them; 0 when the text does not start with one.</param>
/// <param name="Yaml">The YAML between the lines.</param>
public readonly record struct FrontMatterBlock(int Length, string Yaml);