using System.Runtime.CompilerServices;
using Xunit.v3;

namespace Scrivener.Tests.Infrastructure;

/// <summary>
/// Test uruchamiany tylko na Windows. Poza Windows zgłaszany jako pominięty (nie jako błąd)
/// z czytelnym powodem. Dodaje trait <c>Category=WindowsOnly</c>, więc można go filtrować:
/// <c>dotnet test --filter Category=WindowsOnly</c> lub <c>Category!=WindowsOnly</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class WindowsOnlyFactAttribute : FactAttribute, ITraitAttribute
{
    public WindowsOnlyFactAttribute(
        [CallerFilePath] string? sourceFilePath = null,
        [CallerLineNumber] int sourceLineNumber = -1)
        : base(sourceFilePath, sourceLineNumber)
    {
        Skip = TestPlatform.WindowsOnlySkipReason;
        SkipUnless = nameof(TestPlatform.IsWindows);
        SkipType = typeof(TestPlatform);
    }

    public IReadOnlyCollection<KeyValuePair<string, string>> GetTraits() =>
        [new("Category", "WindowsOnly")];
}

/// <summary>Odpowiednik <see cref="WindowsOnlyFactAttribute"/> dla testów parametryzowanych.</summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class WindowsOnlyTheoryAttribute : TheoryAttribute, ITraitAttribute
{
    public WindowsOnlyTheoryAttribute(
        [CallerFilePath] string? sourceFilePath = null,
        [CallerLineNumber] int sourceLineNumber = -1)
        : base(sourceFilePath, sourceLineNumber)
    {
        Skip = TestPlatform.WindowsOnlySkipReason;
        SkipUnless = nameof(TestPlatform.IsWindows);
        SkipType = typeof(TestPlatform);
    }

    public IReadOnlyCollection<KeyValuePair<string, string>> GetTraits() =>
        [new("Category", "WindowsOnly")];
}
