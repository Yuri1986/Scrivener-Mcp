using System.Reflection;

namespace Scrivener.Tests.Unit.Architecture.WhenInspectingSrcAssemblies;

/// <summary>
/// Which way the three src assemblies and their folders may depend on each other, by the assemblies referenced and
/// the types named in signatures (ADR 0014). A new allow-list entry needs the author's approval; an entry that is no
/// longer needed fails the test.
/// </summary>
public class ShouldKeepDependencyDirection : ArchitectureTestBase
{
    private const string AskTheAuthor = "Move the dependency behind an abstraction, or ask the author to approve an allow-list entry.";

    private static readonly Dictionary<string, string> AllowedModelsToServices = new(StringComparer.Ordinal);

    [Test]
    public async Task ForCoreAssemblyReferences()
    {
        var offenders = ForbiddenReferences(CoreAssembly, WikiAssembly, McpAssembly);

        await Assert.That(offenders).IsEmpty().Because("Scrivener.Core references no MCP, no hosting, Scrivener.Wiki or Scrivener.Mcp");
    }

    [Test]
    public async Task ForWikiAssemblyReferences()
    {
        var offenders = ForbiddenReferences(WikiAssembly, McpAssembly);

        await Assert.That(offenders).IsEmpty().Because("Scrivener.Wiki references no MCP, no hosting and not Scrivener.Mcp");
    }

    [Test]
    public async Task ForModelsUsingServices()
    {
        var offenders = Offenders(ModelsUsingServices(), AllowedModelsToServices);

        await Assert.That(offenders).IsEmpty().Because($"models don't use services. {AskTheAuthor}");
    }

    [Test]
    [Arguments("Scrivener.Core.Text", "Scrivener.Core.Rtf")]
    [Arguments("Scrivener.Core.Text", "Scrivener.Core.Markdown")]
    [Arguments("Scrivener.Core.Rtf", "Scrivener.Core.Markdown")]
    public async Task ForFormattedTextFolders(string lower, string higher)
    {
        var offenders = AllSourceTypes()
            .Where(type => IsUnder(type, lower))
            .SelectMany(type => ReferencedTypes(type).Where(used => IsUnder(used, higher)).Select(used => $"{type.FullName} -> {used.FullName}"))
            .Distinct()
            .ToList();

        await Assert.That(offenders).IsEmpty().Because("Rtf builds on Text, and Markdown on both, never the other way round");
    }

    [Test]
    public async Task ForUnusedAllowListEntries()
    {
        var stale = Stale(ModelsUsingServices(), AllowedModelsToServices).ToList();

        await Assert.That(stale).IsEmpty().Because("an allow-list entry that is no longer needed is removed");
    }

    private static List<string> ForbiddenReferences(Assembly assembly, params Assembly[] forbidden)
    {
        var names = forbidden.Select(f => f.GetName().Name).ToHashSet(StringComparer.Ordinal);
        return [.. assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .Where(name => names.Contains(name) || name.StartsWith("ModelContextProtocol", StringComparison.Ordinal) ||
                name.StartsWith("Microsoft.Extensions.Hosting", StringComparison.Ordinal))];
    }

    private static List<(Type Type, Type Used)> ModelsUsingServices() =>
        [.. AllSourceTypes()
            .Where(type => InNamespace(type, "Models"))
            .SelectMany(type => ReferencedTypes(type)
                .Where(used => IsOurs(used) && InNamespace(used, "Services"))
                .Select(used => (type, used)))];

    private static List<string> Offenders(List<(Type Type, Type Used)> uses, Dictionary<string, string> allowed) =>
        [.. uses.Where(use => !allowed.ContainsKey(use.Type.FullName!)).Select(use => $"{use.Type.FullName} -> {use.Used.FullName}")];

    private static IEnumerable<string> Stale(List<(Type Type, Type Used)> uses, Dictionary<string, string> allowed)
    {
        var offending = uses.Select(use => use.Type.FullName!).ToHashSet(StringComparer.Ordinal);
        return allowed.Keys.Where(entry => !offending.Contains(entry));
    }

    private static bool IsUnder(Type type, string folder) => type.Namespace?.StartsWith(folder + ".", StringComparison.Ordinal) == true;

    private static bool IsOurs(Type type) => type.Namespace?.StartsWith("Scrivener.", StringComparison.Ordinal) == true;
}