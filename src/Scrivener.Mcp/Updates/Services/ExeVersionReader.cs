using System.Buffers.Binary;
using System.Reflection.PortableExecutable;
using System.Text;

using Scrivener.Core.IO.Abstractions;


namespace Scrivener.Mcp.Updates.Services;

/// <summary>
/// Reads the product version from the bytes of an exe. <see cref="System.Diagnostics.FileVersionInfo"/> is not used, because after an update
/// the running server got its own old version from it, although the file under that name was already the new one.
/// </summary>
internal sealed class ExeVersionReader
{
    private readonly ISharedFileReader _files;

    public ExeVersionReader(ISharedFileReader files)
    {
        ArgumentNullException.ThrowIfNull(files);

        _files = files;
    }

    /// <summary>The version text, or <c>null</c> when the file is not an exe or has no version.</summary>
    public string? Read(string path)
    {
        try
        {
            using var stream = _files.OpenRead(path);
            using var exe = new PEReader(stream);
            if (exe.PEHeaders.PEHeader is not { ResourceTableDirectory: { Size: > 0 } resources })
            {
                return null;
            }

            // Other resources of a single-file exe contain version texts of .NET itself, so only the version resource is searched.
            var section = exe.GetSectionData(resources.RelativeVirtualAddress).GetContent().AsSpan();
            if (FindVersionResource(section) is not { } entry)
            {
                return null;
            }

            var content = exe.GetSectionData(entry.Address).GetContent().AsSpan();
            content = content[..Math.Min(content.Length, entry.Size)];

            // UTF-16 text: the key, its terminator, padding and the value.
            var key = Encoding.Unicode.GetBytes("ProductVersion\0");
            var start = content.IndexOf(key);
            if (start < 0)
            {
                return null;
            }

            var rest = content[(start + key.Length)..];
            var text = Encoding.Unicode.GetString(rest[..Math.Min(rest.Length & ~1, 512)]).TrimStart('\0');
            var end = text.IndexOf('\0', StringComparison.Ordinal);
            return end > 0 ? text[..end] : null;
        }
        catch (Exception e) when (e is BadImageFormatException or ArgumentOutOfRangeException)
        {
            return null;
        }
    }
    /// <summary>The resource directory is a tree of three levels: type, name and language. Offsets are relative to its start.</summary>
    private static (int Address, int Size)? FindVersionResource(ReadOnlySpan<byte> directory)
    {
        const int versionType = 16;
        const int header = 16;
        const int entrySize = 8;
        const uint subdirectory = 0x80000000;

        var offset = 0;
        for (var level = 0; ; level++)
        {
            var table = directory[offset..];
            var count = BinaryPrimitives.ReadUInt16LittleEndian(table[12..]) + BinaryPrimitives.ReadUInt16LittleEndian(table[14..]);
            uint? found = null;
            for (var i = 0; i < count && found is null; i++)
            {
                var entry = table[(header + (i * entrySize))..];
                if (level > 0 || BinaryPrimitives.ReadUInt32LittleEndian(entry) == versionType)
                {
                    found = BinaryPrimitives.ReadUInt32LittleEndian(entry[4..]);
                }
            }

            if (found is not { } next || level > 2)
            {
                return null;
            }

            offset = (int)(next & ~subdirectory);
            if ((next & subdirectory) == 0)
            {
                var data = directory[offset..];
                return (BinaryPrimitives.ReadInt32LittleEndian(data), BinaryPrimitives.ReadInt32LittleEndian(data[4..]));
            }
        }
    }
}