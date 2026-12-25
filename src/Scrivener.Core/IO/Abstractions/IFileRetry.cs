namespace Scrivener.Core.IO.Abstractions;

public interface IFileRetry
{
    /// <summary>Runs a file operation again while another program (an antivirus, a sync client) holds the file for a moment.</summary>
    void Run(Action action);
}