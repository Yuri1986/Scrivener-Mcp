namespace Scrivener.Core.IO.Abstractions;

/// <summary>
/// Writes the server's own records: the backups, the mark of an unfinished change and the journal. A call returns once the bytes are on the disk.
/// A separate interface makes it possible to test a failure of a backup or of the journal.
/// </summary>
public interface IDurableFiles
{
    /// <summary>Writes a file that does not exist yet. Under its name there is its whole content or no file at all, also after a crash.</summary>
    void Create(string path, byte[] content);

    /// <summary>Adds a line to the end of a file and creates the file when it is missing. A last line cut short by a crash stays a line of its own.</summary>
    void AppendLine(string path, string line);
}