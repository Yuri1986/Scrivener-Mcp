using System.Buffers.Binary;

namespace Scrivener.Core.Rtf;

/// <summary>Obraz do osadzenia w dokumencie. Wymiary w pikselach; <c>DisplayWidth</c> to życzenie autora, 0 = rozmiar obrazu.</summary>
public sealed record RtfImage(byte[] Content, bool IsPng, int Width, int Height)
{
    // Szerokość tekstu na domyślnej stronie Scrivenera i wysokość, przy której obraz mieści się na niej w całości.
    private const int MaxWidth = 8640;
    private const int MaxHeight = 12000;
    private const int TwipsPerPixel = 15;

    public int DisplayWidth { get; init; }

    /// <summary>Zastępuje obraz tam, gdzie liczy się tylko to, że jest.</summary>
    internal static RtfImage Placeholder { get; } = new([], false, 1, 1);

    /// <summary>Rozmiar w dokumencie, w twipach, z zachowaniem proporcji.</summary>
    internal (int Width, int Height) Size
    {
        get
        {
            var wanted = (DisplayWidth > 0 ? DisplayWidth : Width) * (double)TwipsPerPixel;
            var width = Math.Min(Math.Min(wanted, MaxWidth), MaxHeight * (double)Width / Height);
            return (Math.Max(1, (int)width), Math.Max(1, (int)(width * Height / Width)));
        }
    }

    /// <summary>Rozpoznaje PNG i JPEG po zawartości; <c>null</c> dla innych i uszkodzonych plików.</summary>
    public static RtfImage? Read(byte[] content)
    {
        ReadOnlySpan<byte> data = content;
        if (data.Length >= 24 && data[..8].SequenceEqual<byte>([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return Create(content, true, BinaryPrimitives.ReadInt32BigEndian(data[16..]), BinaryPrimitives.ReadInt32BigEndian(data[20..]));
        }

        if (!data.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8]))
        {
            return null;
        }

        // Segmenty JPEG: znacznik i długość; wymiary są w segmencie ramki (SOF).
        var i = 2;
        while (i + 9 <= data.Length && data[i] == 0xFF)
        {
            var marker = data[i + 1];
            if (marker == 0xFF)
            {
                i++;
            }
            else if (marker is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC))
            {
                return Create(content, false, BinaryPrimitives.ReadUInt16BigEndian(data[(i + 7)..]), BinaryPrimitives.ReadUInt16BigEndian(data[(i + 5)..]));
            }
            else
            {
                i += 2 + BinaryPrimitives.ReadUInt16BigEndian(data[(i + 2)..]);
            }
        }

        return null;
    }

    private static RtfImage? Create(byte[] content, bool isPng, int width, int height) =>
        width is > 0 and <= 65535 && height is > 0 and <= 65535 ? new RtfImage(content, isPng, width, height) : null;
}
