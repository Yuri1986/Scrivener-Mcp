namespace Scrivener.Core.IO;

/// <summary>
/// Odczyt plików bez blokowania innych procesów (Scrivener, OneDrive, antywirus):
/// zawsze <see cref="FileShare.ReadWrite"/> | <see cref="FileShare.Delete"/>.
/// </summary>
public static class SharedFile
{
    public const FileShare ReadShare = FileShare.ReadWrite | FileShare.Delete;

    public static FileStream OpenRead(string path) =>
        new(path, new FileStreamOptions
        {
            Mode = FileMode.Open,
            Access = FileAccess.Read,
            Share = ReadShare,
            Options = FileOptions.SequentialScan,
        });

    public static byte[] ReadAllBytes(string path)
    {
        using var stream = OpenRead(path);
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }
}
