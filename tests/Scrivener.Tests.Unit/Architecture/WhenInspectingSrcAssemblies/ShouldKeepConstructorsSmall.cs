using System.Reflection;

namespace Scrivener.Tests.Unit.Architecture.WhenInspectingSrcAssemblies;

/// <summary>
/// No class in the src assemblies takes more than <see cref="Limit" /> parameters in a non-private constructor
/// (ADR 0014). A larger class would be a ratchet: it keeps its current count as its own ceiling, and its entry
/// is removed once the class is back under the limit.
/// </summary>
public class ShouldKeepConstructorsSmall : ArchitectureTestBase
{
    private const int Limit = 10;

    private const string Advice = "Split the class, or ask the author to approve an allow-list entry.";

    // Measured on 2026-12-25: two positional records. Each count is a ceiling that may only come down.
    private static readonly Dictionary<string, int> Allowed = new(StringComparer.Ordinal)
    {
        // What one import of an article needs, gathered once and passed as one value.
        ["Scrivener.Core.Writing.Models.ArticleImport"] = 11,

        // The result of get_metadata: its fields are the tool's public contract.
        ["Scrivener.Mcp.Tools.Models.DocumentMetadata"] = 11,
    };

    [Test]
    public async Task ForEveryClass()
    {
        var offenders = Largest()
            .Where(pair => pair.Value > Allowed.GetValueOrDefault(pair.Key, Limit))
            .Select(pair => $"{pair.Key}: {pair.Value} parameters (ceiling {Allowed.GetValueOrDefault(pair.Key, Limit)})")
            .ToList();

        await Assert.That(offenders).IsEmpty().Because($"a constructor has at most {Limit} parameters. {Advice}");
    }

    [Test]
    public async Task ForUnusedAllowListEntries()
    {
        var largest = Largest();
        var stale = Allowed
            .Where(entry => largest.GetValueOrDefault(entry.Key) < entry.Value)
            .Select(entry => $"{entry.Key}: allowed {entry.Value}, now {largest.GetValueOrDefault(entry.Key)}")
            .ToList();

        await Assert.That(stale).IsEmpty()
            .Because("a ceiling comes down with the class: lower it, or remove the entry once the class is within the limit");
    }

    private static Dictionary<string, int> Largest() =>
        AllSourceTypes()
            .Where(type => type.IsClass || (type.IsValueType && !type.IsEnum))
            .Select(type => (Name: type.FullName!, Count: type
                .GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .Where(c => !c.IsPrivate)
                .Select(c => c.GetParameters().Length)
                .DefaultIfEmpty(0)
                .Max()))
            .Where(pair => pair.Count > Limit || Allowed.ContainsKey(pair.Name))
            .ToDictionary(pair => pair.Name, pair => pair.Count, StringComparer.Ordinal);
}