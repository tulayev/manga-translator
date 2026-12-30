namespace MangaTranslator.Application.Imaging;

/// <summary>Turns image files into pixels and back.</summary>
public interface IPageImageCodec
{
    /// <summary>Decodes a file and applies the rotation stored in it.</summary>
    PageImage Decode(ReadOnlyMemory<byte> file);

    /// <summary>Encodes without any loss of quality.</summary>
    byte[] EncodePng(PageImage image);
}
