namespace idinvidal.Server.Data.Entities;

/// <summary>訪客透過聯絡表單送出的訊息，屬於個人資料，超過保存期限會自動刪除。</summary>
public class ContactMessage : EntityBase
{
    public required string Name { get; set; }
    public required string Email { get; set; }
    public required string Message { get; set; }
    public bool IsRead { get; set; }

    public MailStatus MailStatus { get; set; }
    public int MailAttempts { get; set; }

    /// <summary>下次寄送時間（UTC）。</summary>
    public DateTime NextAttemptAt { get; set; }
    public DateTime? SentAt { get; set; }
}

public enum MailStatus : byte
{
    Pending = 0,
    Sent = 1,
    Failed = 2,
}
