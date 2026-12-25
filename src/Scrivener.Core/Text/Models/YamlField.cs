namespace Scrivener.Core.Text.Models;

/// <summary>A field of the <c>scrivener:</c> block, with its value already written as YAML.</summary>
public readonly record struct YamlField(string Name, string Value);