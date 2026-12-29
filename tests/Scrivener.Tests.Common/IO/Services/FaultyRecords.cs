using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.IO.Services;
using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Common.IO.Services;

/// <summary>Writes the server's backups and journal for real, except the file with the given name: writing that one fails.</summary>
public sealed class FaultyRecords : IDurableFiles
{
    private readonly string _failingFile;
    private readonly DurableFiles _inner = new(TestParts.FileSystem);

    public FaultyRecords(string failingFile)
    {
        _failingFile = failingFile;
    }

    public void Create(string path, byte[] content)
    {
        Fail(path);
        _inner.Create(path, content);
    }

    public void AppendLine(string path, string line)
    {
        Fail(path);
        _inner.AppendLine(path, line);
    }

    private void Fail(string path)
    {
        if (Path.GetFileName(path) == _failingFile)
        {
            throw new IOException("Disk full");
        }
    }
}