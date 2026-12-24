using System.Runtime.CompilerServices;
using Xunit.v3;

namespace Scrivener.Tests.Infrastructure;

/// <summary>
/// A test that runs only on Windows. Elsewhere it is reported as skipped (not failed)
/// with a clear reason. Adds the trait <c>Category=WindowsOnly</c>, so it can be filtered:
/// <c>dotnet test --filter-trait Category=WindowsOnly</c> or <c>--filter-not-trait Category=WindowsOnly</c>.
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

/// <summary>Counterpart of <see cref="WindowsOnlyFactAttribute"/> for parameterized tests.</summary>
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
