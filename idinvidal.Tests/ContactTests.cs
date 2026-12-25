using System.Net;
using System.Net.Http.Json;
using idinvidal.Server.Contact;
using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace idinvidal.Tests;

public class ContactTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
{
    private sealed class FakeSender : IMailSender
    {
        public bool Fail { get; set; }
        public List<ContactMessage> Sent { get; } = [];
        public bool IsConfigured => true;

        public Task SendAsync(ContactMessage message, CancellationToken cancellationToken)
        {
            if (Fail)
            {
                throw new InvalidOperationException("SMTP 失敗");
            }
            Sent.Add(message);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Failed_mail_is_retried_then_can_be_resent_from_admin()
    {
        var sender = new FakeSender { Fail = true };
        await using var factory = CreateFactory(sender);
        var worker = factory.Services.GetRequiredService<ContactMailWorker>();
        await using var db = fixture.CreateContext();
        // 直接寫入，避免背景工作同時處理
        var message = new ContactMessage { Name = "重試", Email = "a@example.test", Message = "內容", NextAttemptAt = DateTime.UtcNow.AddMinutes(-1) };
        db.Add(message);
        await db.SaveChangesAsync();

        for (var i = 0; i < 5; i++)
        {
            await worker.ProcessAsync(default);
            await db.ContactMessages.Where(x => x.Id == message.Id && x.MailStatus == MailStatus.Pending)
                .ExecuteUpdateAsync(x => x.SetProperty(m => m.NextAttemptAt, DateTime.UtcNow.AddMinutes(-1)));
        }
        Assert.Equal(MailStatus.Failed, await StatusAsync(message.Id));

        await AdminClient.CreateAdminAsync(factory);
        var admin = new AdminClient(factory);
        await admin.SignInWithNewMfaAsync();
        Assert.Contains("寄送失敗", await admin.GetHtmlAsync("/admin/messages"));
        sender.Fail = false;
        await admin.PostAsync($"/admin/messages/resend/{message.Id}", [], $"/admin/messages/detail/{message.Id}");
        await WaitUntilAsync(async () => await StatusAsync(message.Id) == MailStatus.Sent);
        Assert.Equal("重試", Assert.Single(sender.Sent).Name);
        Assert.True(await db.ContactMessages.AsNoTracking().Where(x => x.Id == message.Id).Select(x => x.IsRead).SingleAsync());
    }

    [Fact]
    public async Task Submitted_message_is_saved_and_mailed()
    {
        var sender = new FakeSender();
        await using var factory = CreateFactory(sender);
        var client = factory.CreateClient();
        // 資料庫時間只到秒並會進位，後半秒送出的訊息也必須立即寄出
        while (DateTime.UtcNow.Millisecond is < 500 or > 600)
        {
            await Task.Delay(10);
        }
        var response = await PostAsync(client, "訪客");
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await WaitUntilAsync(() => Task.FromResult(sender.Sent.Any(x => x.Name == "訪客")));
    }

    [Fact]
    public async Task Spam_is_ignored_and_invalid_input_and_floods_are_rejected()
    {
        await using var factory = CreateFactory(new FakeSender());
        var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.NoContent, (await PostAsync(client, "機器人", website: "http://spam")).StatusCode);
        await using var db = fixture.CreateContext();
        Assert.False(await db.ContactMessages.AnyAsync(x => x.Name == "機器人"));

        var invalid = await PostAsync(client, "x", email: "not-an-email");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        HttpResponseMessage last = null!;
        for (var i = 0; i < 5; i++)
        {
            last = await PostAsync(client, "機器人", website: "x");
        }
        Assert.Equal(HttpStatusCode.TooManyRequests, last.StatusCode);
        Assert.Equal("application/problem+json", last.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Expired_messages_are_deleted()
    {
        await using var factory = CreateFactory(new FakeSender());
        await using var db = fixture.CreateContext();
        var message = new ContactMessage { Name = "過期", Email = "a@example.test", Message = "x", MailStatus = MailStatus.Sent };
        db.Add(message);
        await db.SaveChangesAsync();
        await db.ContactMessages.Where(x => x.Id == message.Id)
            .ExecuteUpdateAsync(x => x.SetProperty(m => m.CreatedAt, DateTime.UtcNow.AddDays(-366)));

        await factory.Services.GetRequiredService<ContactMailWorker>().ProcessAsync(default);
        Assert.False(await db.ContactMessages.AnyAsync(x => x.Id == message.Id));
    }

    [Fact]
    public void Mail_headers_cannot_be_injected()
    {
        var mail = SmtpMailSender.CreateMail(
            new ContactMessage { Name = "a\r\nBcc: victim@example.test", Email = "a@example.test", Message = "x" },
            new SmtpOptions { From = "from@example.test", To = "to@example.test" });
        Assert.Empty(mail.Bcc);
        using var stream = new MemoryStream();
        mail.WriteTo(stream);
        // 內文可以有換行，標頭區（第一個空行之前）不可以多出一行
        var headers = System.Text.Encoding.UTF8.GetString(stream.ToArray()).ReplaceLineEndings("\n").Split("\n\n")[0];
        Assert.DoesNotContain("\nBcc:", headers);
    }

    private IdinvidalServerFactory CreateFactory(FakeSender sender) =>
        new("Production", fixture.ConnectionString, services => services.AddSingleton<IMailSender>(sender));

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string name, string email = "v@example.test", string? website = null) =>
        client.PostAsJsonAsync("/api/contact", new { name, email, message = "您好", website });

    private async Task<MailStatus> StatusAsync(int id)
    {
        await using var db = fixture.CreateContext();
        return await db.ContactMessages.Where(x => x.Id == id).Select(x => x.MailStatus).SingleAsync();
    }

    private static async Task WaitUntilAsync(Func<Task<bool>> condition)
    {
        for (var i = 0; i < 100; i++)
        {
            if (await condition())
            {
                return;
            }
            await Task.Delay(100);
        }
        Assert.Fail("等待逾時");
    }
}
