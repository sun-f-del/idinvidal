namespace idinvidal.Server.Contact;

/// <summary>聯絡通知信設定（Smtp 區段）。密碼請放在 User Secrets 或環境變數。</summary>
public class SmtpOptions
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string UserName { get; set; } = "";
    public string Password { get; set; } = "";

    /// <summary>寄件地址，通常需與 SMTP 帳號相同。</summary>
    public string From { get; set; } = "";

    /// <summary>收到通知的信箱。</summary>
    public string To { get; set; } = "";

    public bool IsConfigured => Host != "" && From != "" && To != "";
}
