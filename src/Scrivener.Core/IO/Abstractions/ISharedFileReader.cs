namespace Scrivener.Core.IO.Abstractions;

/// <summary>Reads files without blocking Scrivener, which may have them open and replaces them when it saves.</summary>
public interface ISharedFileReader
{
    FileStream OpenRead(string path);

    byte[] ReadAllBytes(string path);
}