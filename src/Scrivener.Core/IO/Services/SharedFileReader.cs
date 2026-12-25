using Scrivener.Core.IO.Abstractions;
namespace Scrivener.Core.IO.Services;

/// <summary>
/// Reads files without locking out other processes (Scrivener, OneDrive, antivirus):
/// always <see cref="FileShare.ReadWrite"/> | <see cref="FileShare.Delete"/>.
/// </summary>
public sealed class SharedFileReader : ISharedFileReader
{
    public const FileShare ReadShare = FileShare.ReadWrite | FileShare.Delete;

    public FileStream OpenRead(string path) =>
        new(path, new FileStreamOptions
        {
            Mode = FileMode.Open,
            Access = FileAccess.Read,
            Share = ReadShare,
            Options = FileOptions.SequentialScan,
        });

    public byte[] ReadAllBytes(string path)
    {
        using var stream = OpenRead(path);
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }
}