namespace idinvidal.Server.Files;

/// <summary>
/// 網站執行時產生的資料目錄（上傳檔、金鑰、日誌），由 Storage:Path 設定。
/// 正式環境應放在網站目錄之外，重新部署才不會被覆蓋。
/// </summary>
public class AppStorage(IConfiguration configuration, IHostEnvironment environment)
{
    public string Root { get; } = Path.GetFullPath(
        configuration["Storage:Path"] is { Length: > 0 } path ? path : "App_Data", environment.ContentRootPath);

    public string Uploads => Path.Combine(Root, "uploads");
    public string Keys => Path.Combine(Root, "keys");
    public string Logs => Path.Combine(Root, "logs");

    private string ContentChangedFile => Path.Combine(Root, "content-changed.txt");

    /// <summary>公開內容最後一次異動的時間，沒有紀錄時為 null。</summary>
    public DateTime? ContentChangedAt =>
        File.Exists(ContentChangedFile) ? File.GetLastWriteTimeUtc(ContentChangedFile) : null;

    public void MarkContentChanged()
    {
        Directory.CreateDirectory(Root);
        File.WriteAllText(ContentChangedFile, DateTime.UtcNow.ToString("O"));
    }
}
