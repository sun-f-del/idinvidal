namespace idinvidal.Server.Files;

public record FileKind(string Extension, string ContentType);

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
            return new(".webp", "image/webp");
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

    /// <returns>檔案不存在時為 null。</returns>
    public string? Find(string storedName) => File.Exists(PathOf(storedName)) ? PathOf(storedName) : null;

    public void Delete(string storedName) => File.Delete(PathOf(storedName));

    private string PathOf(string storedName) => Path.Combine(_root, Path.GetFileName(storedName));
}
