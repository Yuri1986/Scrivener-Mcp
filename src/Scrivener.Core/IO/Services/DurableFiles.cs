using System.IO.Abstractions;
using System.Text;

using Scrivener.Core.IO.Abstractions;

namespace Scrivener.Core.IO.Services;

/// <summary>Writes through to the disk before it returns. A new file gets its name only when it is complete.</summary>
public sealed class DurableFiles : IDurableFiles
{
    private readonly IFileSystem _fileSystem;

    public DurableFiles(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);

        _fileSystem = fileSystem;
    }

    public void Create(string path, byte[] content)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(content);

        var temporary = Path.Combine(Path.GetDirectoryName(path)!, $".{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(content);
                stream.Flush(flushToDisk: true);
            }

            _fileSystem.File.Move(temporary, path);
        }
        finally
        {
            _fileSystem.File.Delete(temporary);
        }
    }

    public void AppendLine(string path, string line)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(line);

        using var stream = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);
        var prefix = "";
        if (stream.Length > 0)
        {
            // A truncated last line (power loss) must not stick to the new one.
            stream.Seek(-1, SeekOrigin.End);
            prefix = stream.ReadByte() == '\n' ? "" : "\n";
        }

        stream.Write(Encoding.UTF8.GetBytes(prefix + line + "\n"));
        stream.Flush(flushToDisk: true);
    }
}