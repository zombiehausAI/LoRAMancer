using LoRAMancer.App.Services;
using SkiaSharp;

namespace LoRAMancer.Tests;

public sealed class ImageThumbnailerTests {
    // 4x2 image with a single red pixel at the source top-left (0,0) and a blue one at top-right (3,0).
    private static SKBitmap Source() {
        SKBitmap bmp = new(4, 2, SKColorType.Rgba8888, SKAlphaType.Opaque);
        bmp.Erase(SKColors.White);
        bmp.SetPixel(0, 0, SKColors.Red);
        bmp.SetPixel(3, 0, SKColors.Blue);
        return bmp;
    }

    [Theory]
    // origin, expected size, expected location of the red source (0,0) pixel, expected location of the blue source (3,0) pixel
    [InlineData(SKEncodedOrigin.TopLeft,     4, 2, 0, 0, 3, 0)]
    [InlineData(SKEncodedOrigin.TopRight,    4, 2, 3, 0, 0, 0)]
    [InlineData(SKEncodedOrigin.BottomRight, 4, 2, 3, 1, 0, 1)]
    [InlineData(SKEncodedOrigin.BottomLeft,  4, 2, 0, 1, 3, 1)]
    [InlineData(SKEncodedOrigin.LeftTop,     2, 4, 0, 0, 0, 3)]
    [InlineData(SKEncodedOrigin.RightTop,    2, 4, 1, 0, 1, 3)]
    [InlineData(SKEncodedOrigin.RightBottom, 2, 4, 1, 3, 1, 0)]
    [InlineData(SKEncodedOrigin.LeftBottom,  2, 4, 0, 3, 0, 0)]
    public void ApplyOrigin_MovesPixelsLikeExifSays(SKEncodedOrigin origin, int w, int h, int rx, int ry, int bx, int by) {
        using SKBitmap src = Source();
        using SKBitmap result = ImageThumbnailer.ApplyOrigin(src, origin);

        Assert.Equal(w, result.Width);
        Assert.Equal(h, result.Height);
        Assert.Equal(SKColors.Red, result.GetPixel(rx, ry));
        Assert.Equal(SKColors.Blue, result.GetPixel(bx, by));
    }

    [Fact]
    public void CreateJpegThumbnail_DownscalesToMaxDimension() {
        using SKBitmap big = new(1000, 500);
        big.Erase(SKColors.Green);
        using SKImage image = SKImage.FromBitmap(big);
        using SKData png = image.Encode(SKEncodedImageFormat.Png, 100);
        using MemoryStream input = new(png.ToArray());

        byte[] jpeg = ImageThumbnailer.CreateJpegThumbnail(input, 400);

        using SKBitmap decoded = SKBitmap.Decode(jpeg);
        Assert.Equal(400, decoded.Width);
        Assert.Equal(200, decoded.Height);
        Assert.Equal(0xFF, jpeg[0]); // JPEG SOI marker
        Assert.Equal(0xD8, jpeg[1]);
    }

    [Fact]
    public void CreateJpegThumbnail_RejectsNonImages() {
        using MemoryStream input = new([1, 2, 3, 4, 5]);
        Assert.ThrowsAny<Exception>(() => ImageThumbnailer.CreateJpegThumbnail(input, 400));
    }
}
