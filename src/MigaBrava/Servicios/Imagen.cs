using SkiaSharp;

namespace MigaBrava.Servicios;

public static class Imagen
{
    public static byte[]? Convertir(IFormFile archivo)
    {
        if (archivo.Length is 0 or > 2097152) return null;
        using var stream = archivo.OpenReadStream();
        using var codec = SKCodec.Create(stream);
        if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg
            or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp)
            || codec.Info.Width is <= 0 or > 4096 || codec.Info.Height is <= 0 or > 4096
            || (long)codec.Info.Width * codec.Info.Height > 12000000) return null;
        using var bitmap = SKBitmap.Decode(codec);
        if (bitmap is null) return null;
        using var foto = SKImage.FromBitmap(bitmap);
        using var datos = foto.Encode(SKEncodedImageFormat.Webp, 85);
        return datos?.ToArray();
    }
}
