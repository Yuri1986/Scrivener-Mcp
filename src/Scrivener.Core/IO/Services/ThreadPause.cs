using Scrivener.Core.IO.Abstractions;

namespace Scrivener.Core.IO.Services;

public sealed class ThreadPause : IPause
{
    public void Wait(TimeSpan time) => Thread.Sleep(time);
}