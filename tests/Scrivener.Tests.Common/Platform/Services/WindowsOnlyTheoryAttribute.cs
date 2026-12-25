using System.Runtime.CompilerServices;

using Xunit;
using Xunit.v3;

namespace Scrivener.Tests.Common.Platform.Services;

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