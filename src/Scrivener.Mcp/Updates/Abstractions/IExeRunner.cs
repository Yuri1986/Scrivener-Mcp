namespace Scrivener.Mcp.Updates.Abstractions;

internal interface IExeRunner
{
    /// <summary>Runs an exe with <c>--version</c> and returns what it printed; empty when it failed or took too long.</summary>
    Task<string> RunVersionAsync(string path, CancellationToken cancellationToken);
}