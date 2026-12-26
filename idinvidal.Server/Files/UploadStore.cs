namespace idinvidal.Server.Files;

public record FileKind(string Extension, string ContentType)
{
    public static readonly FileKind WebP = new(".webp", "image/webp");

    public bool IsImage => ContentType.StartsWith("image/");
}

/// <summary>
/// 上傳檔案的儲存。檔案放在網站目錄之外，檔名由系統產生，
/// 並以檔案開頭的特徵碼判斷類型，不信任使用者提供的副檔名與 Content-Type。
/// </summary>
public class UploadStore(AppStorage storage)
{
    public const long MaxBytes = 10 * 1024 * 1024;

    // 不接受 SVG 與 HTML，因為可夾帶指令碼
    public const string AllowedDescription = "PDF、PNG、JPEG 或 WebP，最大 10 MB";

    private readonly string _root = storage.Uploads;

    /// <returns>不是允許的檔案類型時為 null。</returns>
    public static async Task<FileKind?> DetectAsync(IFormFile file)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var length = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
        if (length < header.Length)
        {
            return null;
        }

        ReadOnlySpan<byte> h = header;
        if (h.StartsWith("%PDF-"u8))
        {
            return new(".pdf", "application/pdf");
        }
        if (h.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return new(".png", "image/png");
        }
        if (h.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
        {
            return new(".jpg", "image/jpeg");
        }
        if (h.StartsWith("RIFF"u8) && h[8..].StartsWith("WEBP"u8))
        {
            return FileKind.WebP;
        }
        return null;
    }

    public async Task<string> SaveAsync(IFormFile file, FileKind kind)
    {
        Directory.CreateDirectory(_root);
        var storedName = $"{Guid.NewGuid():N}{kind.Extension}";
        await using var target = new FileStream(PathOf(storedName), FileMode.CreateNew);
        await file.CopyToAsync(target);
        return storedName;
    }

    /// <summary>儲存原尺寸與小圖。小圖的檔名由原尺寸的檔名推得，不需記錄在資料庫。</summary>
    public async Task<string> SaveAsync(ProcessedImage image)
    {
        Directory.CreateDirectory(_root);
        var storedName = $"{Guid.NewGuid():N}{FileKind.WebP.Extension}";
        try
        {
            await File.WriteAllBytesAsync(PathOf(storedName), image.Full);
            foreach (var (width, content) in image.Smaller)
            {
                await File.WriteAllBytesAsync(SmallerPathOf(storedName, width), content);
            }
        }
        catch
        {
            Delete(storedName);
            throw;
        }
        return storedName;
    }

    /// <summary>尋找小圖，格式一律為 WebP。</summary>
    /// <returns>不提供這個寬度、原圖較窄，或檔案在加入此功能前上傳時為 null。</returns>
    public string? FindSmaller(string storedName, int width) =>
        ImageProcessor.SmallerWidths.Contains(width) && File.Exists(SmallerPathOf(storedName, width))
            ? SmallerPathOf(storedName, width)
            : null;

    /// <returns>檔案不存在時為 null。</returns>
    public string? Find(string storedName) => File.Exists(PathOf(storedName)) ? PathOf(storedName) : null;

    /// <summary>刪除檔案與它的小圖。</summary>
    public void Delete(string storedName)
    {
        File.Delete(PathOf(storedName));
        foreach (var width in ImageProcessor.SmallerWidths)
        {
            File.Delete(SmallerPathOf(storedName, width));
        }
    }

    private string SmallerPathOf(string storedName, int width) =>
        PathOf($"{Path.GetFileNameWithoutExtension(storedName)}-{width}{FileKind.WebP.Extension}");

    private string PathOf(string storedName) => Path.Combine(_root, Path.GetFileName(storedName));
}
