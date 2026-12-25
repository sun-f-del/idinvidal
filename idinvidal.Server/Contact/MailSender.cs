using idinvidal.Server.Data.Entities;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace idinvidal.Server.Contact;

public interface IMailSender
{
    bool IsConfigured { get; }
    Task SendAsync(ContactMessage message, CancellationToken cancellationToken);
}

public class SmtpMailSender(IOptions<SmtpOptions> options) : IMailSender
{
    private readonly SmtpOptions _options = options.Value;

    public bool IsConfigured => _options.IsConfigured;

    public async Task SendAsync(ContactMessage message, CancellationToken cancellationToken)
    {
        using var client = new SmtpClient { Timeout = 30_000 };
        // 465 為直接加密，其他連接埠要求 STARTTLS，不允許以明文傳送
        var security = _options.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
        await client.ConnectAsync(_options.Host, _options.Port, security, cancellationToken);
        if (_options.UserName != "")
        {
            await client.AuthenticateAsync(_options.UserName, _options.Password, cancellationToken);
        }
        await client.SendAsync(new MailKit.SendRequest(CreateMail(message, _options)), cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }

    public static MimeMessage CreateMail(ContactMessage message, SmtpOptions options)
    {
        var mail = new MimeMessage { Subject = "履歷網站有新的聯絡訊息" };
        mail.From.Add(MailboxAddress.Parse(options.From));
        mail.To.Add(MailboxAddress.Parse(options.To));
        // 直接回覆即可寄給訪客
        mail.ReplyTo.Add(new MailboxAddress(message.Name, message.Email));
        mail.Body = new TextPart("plain")
        {
            Text = $"姓名：{message.Name}\nEmail：{message.Email}\n\n{message.Message}\n",
        };
        return mail;
    }
}
