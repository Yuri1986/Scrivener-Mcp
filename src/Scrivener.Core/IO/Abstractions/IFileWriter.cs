namespace Scrivener.Core.IO.Abstractions;

/// <summary>Writing and deleting project files. A separate interface makes it possible to test a failure halfway through a change.</summary>
public interface IFileWriter
{
    void Write(string path, byte[] content);

    void Delete(string path);
}