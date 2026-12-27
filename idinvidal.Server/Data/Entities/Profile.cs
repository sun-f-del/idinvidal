namespace idinvidal.Server.Data.Entities;

/// <summary>個人資料，整個系統只有一筆（Id 固定為 1）。</summary>
public class Profile : EntityBase
{
    public const int SingletonId = 1;

    public required string FullName { get; set; }

    /// <summary>定位一句話。</summary>
    public required string Headline { get; set; }

    public required string Summary { get; set; }

    /// <summary>個人故事／動機，顯示在首頁，選填。</summary>
    public string? Story { get; set; }

    /// <summary>不在網站公開，只供 PDF 使用。</summary>
    public string? Email { get; set; }

    /// <summary>不在網站公開。</summary>
    public string? Phone { get; set; }

    public string? Location { get; set; }
    public string? GitHubUrl { get; set; }
    public string? LinkedInUrl { get; set; }
}
