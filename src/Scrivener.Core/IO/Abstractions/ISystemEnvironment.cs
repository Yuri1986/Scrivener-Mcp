namespace Scrivener.Core.IO.Abstractions;

/// <summary>Reads the environment of the process, so that code that depends on it can be tested.</summary>
public interface ISystemEnvironment
{
    /// <summary>The value of the variable, or <see langword="null"/> when it is not set.</summary>
    string? Variable(string name);
}