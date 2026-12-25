using Scrivener.Core.IO.Abstractions;

namespace Scrivener.Core.IO.Services;

/// <summary>A real wait. The one place that may block a thread (docs/decisions/0014-guardrail-checks.md).</summary>
public sealed class ThreadPause : IPause
{
#pragma warning disable RS0030 // This class is the abstraction the ban points to.
    public void Wait(TimeSpan time) => Thread.Sleep(time);
#pragma warning restore RS0030
}