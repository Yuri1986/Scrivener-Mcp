using Scrivener.Core.Project;

namespace Scrivener.Tests.Infrastructure;

public sealed class FakeProcessDetector : IScrivenerProcessDetector
{
    private readonly bool _running;

    public FakeProcessDetector(bool running)
    {
        _running = running;
    }

    public bool IsRunning() => _running;
}