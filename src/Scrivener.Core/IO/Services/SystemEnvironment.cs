using Scrivener.Core.IO.Abstractions;

namespace Scrivener.Core.IO.Services;

/// <summary>The real environment of the process. The one place that may read it (docs/decisions/0014-guardrail-checks.md).</summary>
public sealed class SystemEnvironment : ISystemEnvironment
{
#pragma warning disable RS0030 // This class is the abstraction the ban points to.
    public string? Variable(string name) => Environment.GetEnvironmentVariable(name);
#pragma warning restore RS0030

    public bool IsWindows => OperatingSystem.IsWindows();

    public string? ProcessPath => Environment.ProcessPath;

    public string BaseDirectory => AppContext.BaseDirectory;
}