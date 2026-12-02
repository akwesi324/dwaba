using Dwaba.Api.Configuration;
using Microsoft.Extensions.Options;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Processing;

namespace Dwaba.Api.Services;

public readonly record struct ProcessedImage(byte[] Full, byte[] Preview);

/// <summary>Validates an upload is really an image, then re-encodes a compressed JPEG at a capped
/// edge length plus a small preview (low-data first). Re-encoding also strips EXIF metadata.</summary>
public class ImageProcessor(IOptions<UploadOptions> options)
{
    private readonly UploadOptions _opt = options.Value;

    public async Task<ProcessedImage?> TryProcessAsync(Stream input, CancellationToken ct = default)
    {
        try
        {
            using var image = await Image.LoadAsync(input, ct);
            var full = await EncodeAsync(image.Clone(c => Fit(c, _opt.ImageMaxEdge)), ct);
            var preview = await EncodeAsync(image.Clone(c => Fit(c, _opt.PreviewMaxEdge)), ct);
            return new ProcessedImage(full, preview);
        }
        catch (Exception ex) when (ex is UnknownImageFormatException or InvalidImageContentException or NotSupportedException)
        {
            return null;
        }
    }

    private static void Fit(IImageProcessingContext ctx, int maxEdge) =>
        ctx.Resize(new ResizeOptions { Mode = ResizeMode.Max, Size = new Size(maxEdge, maxEdge) });

    private async Task<byte[]> EncodeAsync(Image image, CancellationToken ct)
    {
        using (image)
        {
            using var ms = new MemoryStream();
            await image.SaveAsJpegAsync(ms, new JpegEncoder { Quality = _opt.JpegQuality }, ct);
            return ms.ToArray();
        }
    }
}
