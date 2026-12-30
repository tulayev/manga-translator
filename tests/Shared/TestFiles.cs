using System.Buffers.Binary;
using System.IO.Compression;
using System.IO.Hashing;
using System.Text;
using SkiaSharp;

namespace MangaTranslator.Tests.Shared;

/// <summary>Creates small, valid and damaged upload files in memory.</summary>
internal static class TestFiles
{
    public static byte[] Png(int width = 120, int height = 160) => Image(SKEncodedImageFormat.Png, width, height);

    public static byte[] Jpeg(int width = 120, int height = 160) => Image(SKEncodedImageFormat.Jpeg, width, height);

    public static byte[] WebP(int width = 120, int height = 160) => Image(SKEncodedImageFormat.Webp, width, height);

    public static byte[] DamagedPng() => Png()[..60];

    /// <summary>A JPEG with an EXIF orientation that turns it by 90 degrees.</summary>
    public static byte[] RotatedJpeg(int width, int height)
    {
        var jpeg = Jpeg(width, height);
        byte[] exif =
        [
            0xFF, 0xE1, 0x00, 0x22, .. "Exif\0\0"u8, .. "MM"u8, 0x00, 0x2A, 0x00, 0x00, 0x00, 0x08,
            0x00, 0x01, 0x01, 0x12, 0x00, 0x03, 0x00, 0x00, 0x00, 0x01, 0x00, 0x06, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        ];
        return [.. jpeg[..2], .. exif, .. jpeg[2..]];
    }

    public static byte[] Zip(params (string Name, byte[] Content)[] entries)
    {
        using var file = new MemoryStream();
        using (var archive = new ZipArchive(file, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in entries)
            {
                using var entry = archive.CreateEntry(name, CompressionLevel.Optimal).Open();
                entry.Write(content);
            }
        }

        return file.ToArray();
    }

    /// <summary>A ZIP whose only entry is marked as encrypted.</summary>
    public static byte[] EncryptedZip()
    {
        var zip = Zip(("page.png", Png()));
        SetEncryptedFlag(zip, "PK\u0003\u0004"u8, flagOffset: 6);
        SetEncryptedFlag(zip, "PK\u0001\u0002"u8, flagOffset: 8);
        return zip;

        static void SetEncryptedFlag(byte[] zip, ReadOnlySpan<byte> signature, int flagOffset) =>
            zip[zip.AsSpan().IndexOf(signature) + flagOffset] |= 1;
    }

    /// <summary>A RAR 5 archive that stores its entries without compression.</summary>
    public static byte[] Rar(params (string Name, byte[] Content)[] entries)
    {
        using var file = new MemoryStream();
        file.Write([0x52, 0x61, 0x72, 0x21, 0x1A, 0x07, 0x01, 0x00]);
        WriteRarBlock(file, [1, 0, 0], []);

        foreach (var (name, content) in entries)
        {
            var nameBytes = Encoding.UTF8.GetBytes(name);
            var checksum = new byte[4];
            BinaryPrimitives.WriteUInt32LittleEndian(checksum, Crc32.HashToUInt32(content));
            byte[] header =
            [
                2, 2, .. VariableInt(content.Length), 4, .. VariableInt(content.Length), 0,
                .. checksum, 0, 1, .. VariableInt(nameBytes.Length), .. nameBytes,
            ];
            WriteRarBlock(file, header, content);
        }

        WriteRarBlock(file, [5, 0, 0], []);
        return file.ToArray();
    }

    public static byte[] Pdf(int pageCount)
    {
        using var file = new MemoryStream();
        using (var document = SKDocument.CreatePdf(file))
        {
            for (var page = 0; page < pageCount; page++)
            {
                using var canvas = document.BeginPage(300, 400);
                canvas.Clear(SKColors.White);
                document.EndPage();
            }

            document.Close();
        }

        return file.ToArray();
    }

    private static byte[] Image(SKEncodedImageFormat format, int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap))
        using (var paint = new SKPaint { Color = SKColors.DarkSlateBlue })
        {
            canvas.Clear(SKColors.White);
            canvas.DrawCircle(width / 2f, height / 2f, width / 4f, paint);
        }

        using var data = bitmap.Encode(format, 90);
        return data.ToArray();
    }

    private static void WriteRarBlock(MemoryStream file, byte[] header, byte[] content)
    {
        byte[] sized = [.. VariableInt(header.Length), .. header];
        var checksum = new byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(checksum, Crc32.HashToUInt32(sized));
        file.Write(checksum);
        file.Write(sized);
        file.Write(content);
    }

    private static byte[] VariableInt(int value)
    {
        var bytes = new List<byte>();
        do
        {
            var next = (byte)(value & 0x7F);
            value >>= 7;
            bytes.Add(value > 0 ? (byte)(next | 0x80) : next);
        }
        while (value > 0);

        return [.. bytes];
    }
}
