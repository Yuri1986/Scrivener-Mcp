namespace Scrivener.Core.IO.Abstractions;

/// <summary>Reads the environment of the process, so that code that depends on it can be tested.</summary>
public interface ISystemEnvironment
{
    /// <summary>The value of the variable, or <see langword="null"/> when it is not set.</summary>
    string? Variable(string name);

    /// <summary>Whether the process runs on Windows.</summary>
    bool IsWindows { get; }

    /// <summary>The path of the exe that started the process, or <see langword="null"/> when the system does not tell.</summary>
    string? ProcessPath { get; }

    /// <summary>The folder the program's files lie in.</summary>
    string BaseDirectory { get; }
}