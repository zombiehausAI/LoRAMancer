using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Processing;

namespace LoRAMancer.App.Services;

public static class ImageThumbnailer {
    /// <summary>Decodes an image, honours EXIF orientation, downscales so neither side exceeds <paramref name="maxDim"/>, and returns JPEG bytes.</summary>
    public static async Task<byte[]> CreateJpegThumbnailAsync(Stream source, int maxDim, CancellationToken token = default) {
        using Image image = await Image.LoadAsync(source, token);
        image.Mutate(x => {
            x.AutoOrient();
            if (image.Width > maxDim || image.Height > maxDim) {
                x.Resize(new ResizeOptions { Size = new Size(maxDim, maxDim), Mode = ResizeMode.Max });
            }
        });

        using MemoryStream ms = new();
        await image.SaveAsJpegAsync(ms, new JpegEncoder { Quality = 85 }, token);
        return ms.ToArray();
    }
}
