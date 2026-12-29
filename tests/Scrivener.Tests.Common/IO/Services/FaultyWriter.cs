using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.IO.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.IO.Models;

namespace Scrivener.Tests.Common.IO.Services;

/// <summary>Writes files for real but breaks the n-th write, in the way the <see cref="WriteFault"/> says.</summary>
public sealed class FaultyWriter : IFileWriter
{
    private readonly int _failingWrite;
    private readonly WriteFault _fault;
    private readonly AtomicFileWriter _inner = new(TestParts.Retry, TestParts.FileSystem);
    private int _count;

    public FaultyWriter(int failingWrite, WriteFault fault = WriteFault.Throws)
    {
        _failingWrite = failingWrite;
        _fault = fault;
    }

    public void Write(string path, byte[] content)
    {
        _count++;
        if ((_count == _failingWrite && _fault == WriteFault.WritesWrongContent) || (_count >= _failingWrite && _fault == WriteFault.KeepsWritingWrongContent))
        {
            _inner.Write(path, [.. content, 0]);
            return;
        }

        if (_count == _failingWrite || (_fault == WriteFault.KeepsThrowing && _count > _failingWrite))
        {
            throw new IOException("Disk full");
        }

        _inner.Write(path, content);
    }

    public void Delete(string path)
    {
        if (_fault == WriteFault.KeepsThrowing)
        {
            throw new IOException("Disk full");
        }

        _inner.Delete(path);
    }
}