using SkiaSharp;

namespace RecipeManager.Api.Services;

/// <summary>Small SkiaSharp helpers for decoding, resizing, rotating, cropping and encoding images.</summary>
public static class ImageProcessing
{
    public static async Task<SKBitmap> DecodeAsync(Stream stream, CancellationToken cancellationToken)
    {
        await using var ms = new MemoryStream();
        await stream.CopyToAsync(ms, cancellationToken);
        ms.Position = 0;
        return SKBitmap.Decode(ms) ?? throw new InvalidOperationException("Unsupported or corrupt image.");
    }

    public static byte[] Encode(SKBitmap bitmap, SKEncodedImageFormat format, int quality)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, quality)
            ?? throw new InvalidOperationException($"Failed to encode image as {format}.");
        return data.ToArray();
    }

    /// <summary>Scales down to fit within a width x height box, preserving aspect ratio.</summary>
    public static SKBitmap ResizeToFit(SKBitmap source, int maxWidth, int maxHeight)
    {
        var scale = Math.Min((double)maxWidth / source.Width, (double)maxHeight / source.Height);
        var width = Math.Max(1, (int)Math.Round(source.Width * scale));
        var height = Math.Max(1, (int)Math.Round(source.Height * scale));
        var info = new SKImageInfo(width, height, source.ColorType, source.AlphaType);
        return source.Resize(info, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
            ?? throw new InvalidOperationException("Failed to resize image.");
    }

    /// <summary>Rotates clockwise by 90, 180 or 270 degrees.</summary>
    public static SKBitmap Rotate(SKBitmap source, int degrees)
    {
        degrees = ((degrees % 360) + 360) % 360;
        if (degrees == 0)
        {
            return source.Copy();
        }

        var swap = degrees is 90 or 270;
        var width = swap ? source.Height : source.Width;
        var height = swap ? source.Width : source.Height;
        var result = new SKBitmap(width, height, source.ColorType, source.AlphaType);
        using var canvas = new SKCanvas(result);
        switch (degrees)
        {
            case 90: canvas.Translate(source.Height, 0); break;
            case 180: canvas.Translate(source.Width, source.Height); break;
            default: canvas.Translate(0, source.Width); break;
        }
        canvas.RotateDegrees(degrees);
        canvas.DrawBitmap(source, 0, 0);
        return result;
    }

    public static SKBitmap Crop(SKBitmap source, SKRectI rect)
    {
        var result = new SKBitmap(rect.Width, rect.Height, source.ColorType, source.AlphaType);
        using var canvas = new SKCanvas(result);
        canvas.DrawBitmap(source, rect, new SKRect(0, 0, rect.Width, rect.Height));
        return result;
    }
}
