namespace Scrivener.Core.IO.Abstractions;

/// <summary>Waits between attempts, so that tests of retries need no real waiting.</summary>
public interface IPause
{
    void Wait(TimeSpan time);
}