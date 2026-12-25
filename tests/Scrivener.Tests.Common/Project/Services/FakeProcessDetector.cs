
using Scrivener.Core.Project.Abstractions;

namespace Scrivener.Tests.Common.Project.Services;

public sealed class FakeProcessDetector : IScrivenerProcessDetector
{
    private readonly bool _running;

    public FakeProcessDetector(bool running)
    {
        _running = running;
    }

    public bool IsRunning() => _running;
}