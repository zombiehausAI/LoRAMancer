using SkiaSharp;

namespace LoRAMancer.App.Services;

public static class ImageThumbnailer {
    /// <summary>Decodes an image, honours EXIF orientation, downscales so neither side exceeds <paramref name="maxDim"/>, and returns JPEG bytes.</summary>
    public static Task<byte[]> CreateJpegThumbnailAsync(Stream source, int maxDim, CancellationToken token = default) =>
        Task.Run(() => CreateJpegThumbnail(source, maxDim, token), token);

    public static byte[] CreateJpegThumbnail(Stream source, int maxDim, CancellationToken token = default) {
        using SKManagedStream managed = new(source);
        using SKCodec codec = SKCodec.Create(managed) ?? throw new InvalidDataException("Unsupported or corrupt image.");
        SKEncodedOrigin origin = codec.EncodedOrigin;

        using SKBitmap decoded = SKBitmap.Decode(codec) ?? throw new InvalidDataException("Could not decode image.");
        token.ThrowIfCancellationRequested();

        using SKBitmap oriented = ApplyOrigin(decoded, origin);
        int w = oriented.Width, h = oriented.Height;
        double scale = Math.Min(1.0, (double)maxDim / Math.Max(w, h));
        int tw = Math.Max(1, (int)Math.Round(w * scale));
        int th = Math.Max(1, (int)Math.Round(h * scale));

        using SKBitmap scaled = scale < 1.0
            ? oriented.Resize(new SKImageInfo(tw, th), new SKSamplingOptions(SKCubicResampler.Mitchell)) ?? throw new InvalidDataException("Resize failed.")
            : oriented.Copy();

        // JPEG has no alpha: flatten onto white so transparent PNGs do not turn black.
        using SKBitmap flat = new(scaled.Width, scaled.Height, SKColorType.Rgba8888, SKAlphaType.Opaque);
        using (SKCanvas canvas = new(flat)) {
            canvas.Clear(SKColors.White);
            canvas.DrawBitmap(scaled, 0, 0);
        }

        using SKImage image = SKImage.FromBitmap(flat);
        using SKData data = image.Encode(SKEncodedImageFormat.Jpeg, 85);
        return data.ToArray();
    }

    /// <summary>Returns a copy of the bitmap transformed so that it displays upright for the given EXIF orientation.</summary>
    public static SKBitmap ApplyOrigin(SKBitmap bitmap, SKEncodedOrigin origin) {
        if (origin is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default) {
            return bitmap.Copy();
        }

        bool swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        int w = bitmap.Width, h = bitmap.Height;
        SKBitmap result = new(swap ? h : w, swap ? w : h, bitmap.ColorType, bitmap.AlphaType);
        using SKCanvas canvas = new(result);

        // Maps source (x, y) to destination: x' = ScaleX*x + SkewX*y + TransX, y' = SkewY*x + ScaleY*y + TransY.
        SKMatrix m = SKMatrix.Identity;
        switch (origin) {
            case SKEncodedOrigin.TopRight:    m.ScaleX = -1; m.TransX = w; break;                                                    // mirror horizontally
            case SKEncodedOrigin.BottomRight: m.ScaleX = -1; m.ScaleY = -1; m.TransX = w; m.TransY = h; break;                        // rotate 180
            case SKEncodedOrigin.BottomLeft:  m.ScaleY = -1; m.TransY = h; break;                                                    // mirror vertically
            case SKEncodedOrigin.LeftTop:     m.ScaleX = 0; m.ScaleY = 0; m.SkewX = 1; m.SkewY = 1; break;                           // transpose
            case SKEncodedOrigin.RightTop:    m.ScaleX = 0; m.ScaleY = 0; m.SkewX = -1; m.SkewY = 1; m.TransX = h; break;             // rotate 90 clockwise
            case SKEncodedOrigin.RightBottom: m.ScaleX = 0; m.ScaleY = 0; m.SkewX = -1; m.SkewY = -1; m.TransX = h; m.TransY = w; break; // transverse
            case SKEncodedOrigin.LeftBottom:  m.ScaleX = 0; m.ScaleY = 0; m.SkewX = 1; m.SkewY = -1; m.TransY = w; break;             // rotate 90 counter-clockwise
        }

        canvas.SetMatrix(m);
        canvas.DrawBitmap(bitmap, 0, 0);
        return result;
    }
}
