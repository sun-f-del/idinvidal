using SkiaSharp;

namespace idinvidal.Server.Files;

/// <param name="Full">原尺寸，用於放大檢視。</param>
/// <param name="Smaller">依寬度分的小圖，只包含比原圖窄的尺寸。</param>
public record ProcessedImage(byte[] Full, IReadOnlyDictionary<int, byte[]> Smaller);

/// <summary>
/// 將上傳的圖片重新編碼為 WebP 並產生小圖。只保留畫面，
/// 拍攝地點、時間與相機等附加資訊不會寫入新檔案。
/// </summary>
public static class ImageProcessor
{
    /// <summary>小圖的寬度。800 供一般手機使用，1280 供高解析度螢幕使用，需與前台 shared/image-sizes.ts 相同。</summary>
    public static readonly int[] SmallerWidths = [800, 1280];

    // 檔案很小的圖片解開後也可能佔用大量記憶體，因此在解碼前檢查
    private const int MaxSide = 10_000;
    private const long MaxPixels = 25_000_000;

    public const string RejectedMessage = "圖片已損壞，或尺寸過大（單邊上限 10,000 像素，總計上限 2,500 萬像素）";

    private const int FullQuality = 90;
    private const int SmallerQuality = 85;

    /// <returns>無法讀取或尺寸過大時為 null。</returns>
    public static ProcessedImage? Process(Stream source)
    {
        using var data = SKData.Create(source);
        using var codec = data is null ? null : SKCodec.Create(data);
        if (codec is null || codec.Info.Width > MaxSide || codec.Info.Height > MaxSide
            || (long)codec.Info.Width * codec.Info.Height > MaxPixels)
        {
            return null;
        }

        // 轉為 sRGB，移除色彩描述檔後顏色才不會改變
        using var srgb = SKColorSpace.CreateSrgb();
        var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Premul, srgb);
        using var decoded = new SKBitmap(info);
        if (codec.GetPixels(info, decoded.GetPixels()) != SKCodecResult.Success)
        {
            return null;
        }

        using var upright = Upright(decoded, codec.EncodedOrigin);
        var image = upright ?? decoded;
        return new(EncodeFull(image, codec.EncodedFormat, data!.Size), SmallerWidths
            .Where(width => width < image.Width)
            .ToDictionary(width => width, width => Resize(image, width)));
    }

    /// <summary>手機照片的方向記在附加資訊中，移除前先實際轉正。</summary>
    /// <returns>不需要轉正時為 null。</returns>
    private static SKBitmap? Upright(SKBitmap source, SKEncodedOrigin origin)
    {
        float w = source.Width, h = source.Height;
        SKMatrix? matrix = origin switch
        {
            SKEncodedOrigin.TopRight => new(-1, 0, w, 0, 1, 0, 0, 0, 1),
            SKEncodedOrigin.BottomRight => new(-1, 0, w, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.BottomLeft => new(1, 0, 0, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.LeftTop => new(0, 1, 0, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightTop => new(0, -1, h, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightBottom => new(0, -1, h, -1, 0, w, 0, 0, 1),
            SKEncodedOrigin.LeftBottom => new(0, 1, 0, -1, 0, w, 0, 0, 1),
            _ => null,
        };
        if (matrix is null)
        {
            return null;
        }

        var isSideways = origin >= SKEncodedOrigin.LeftTop;
        var result = new SKBitmap(source.Info.WithSize(
            isSideways ? source.Height : source.Width, isSideways ? source.Width : source.Height));
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.Transparent);
        canvas.SetMatrix(matrix.Value);
        canvas.DrawBitmap(source, 0, 0, SKSamplingOptions.Default);
        return result;
    }

    /// <summary>截圖以無損保存，文字才清楚；照片或無損反而比較大時改用高品質壓縮。</summary>
    private static byte[] EncodeFull(SKBitmap image, SKEncodedImageFormat format, long sourceSize)
    {
        if (format != SKEncodedImageFormat.Jpeg)
        {
            var lossless = Encode(image, new(SKWebpEncoderCompression.Lossless, 50));
            if (lossless.Length <= sourceSize)
            {
                return lossless;
            }
        }
        return Encode(image, new(SKWebpEncoderCompression.Lossy, FullQuality));
    }

    private static byte[] Resize(SKBitmap image, int width)
    {
        var height = Math.Max(1, (int)Math.Round((double)image.Height * width / image.Width));
        using var resized = image.Resize(image.Info.WithSize(width, height), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
            ?? throw new InvalidOperationException("無法縮小圖片");
        return Encode(resized, new(SKWebpEncoderCompression.Lossy, SmallerQuality));
    }

    private static byte[] Encode(SKBitmap image, SKWebpEncoderOptions options)
    {
        using var pixels = image.PeekPixels();
        using var data = pixels.Encode(options) ?? throw new InvalidOperationException("無法編碼圖片");
        return data.ToArray();
    }
}
