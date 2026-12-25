using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Contact;

/// <summary>通知背景工作立即處理新訊息，不必等下一次輪詢。</summary>
public class ContactSignal
{
    private readonly SemaphoreSlim _semaphore = new(0, 1);

    public void Notify()
    {
        try
        {
            _semaphore.Release();
        }
        catch (SemaphoreFullException)
        {
            // 已有尚未處理的通知
        }
    }

    public Task WaitAsync(TimeSpan timeout, CancellationToken cancellationToken) =>
        _semaphore.WaitAsync(timeout, cancellationToken);
}

/// <summary>寄送聯絡通知信（失敗時延後重試），並刪除超過保存期限的訊息。</summary>
public class ContactMailWorker(
    IServiceScopeFactory scopes, IMailSender sender, ContactSignal signal,
    IConfiguration configuration, ILogger<ContactMailWorker> logger) : BackgroundService
{
    private static readonly TimeSpan[] RetryDelays =
        [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(30), TimeSpan.FromHours(2)];

    private readonly int _retentionDays = configuration.GetValue("Contact:RetentionDays", 365);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await signal.WaitAsync(TimeSpan.FromMinutes(1), stoppingToken);
            try
            {
                await ProcessAsync(stoppingToken);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogError(e, "處理聯絡訊息失敗，稍後重試");
            }
        }
    }

    public async Task ProcessAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var expired = DateTime.UtcNow.AddDays(-_retentionDays);
        await db.ContactMessages.Where(x => x.CreatedAt < expired).ExecuteDeleteAsync(cancellationToken);

        if (!sender.IsConfigured)
        {
            return;
        }

        // 資料庫時間只到秒並會進位，剛寫入的訊息可能晚於現在，因此多取一秒
        var due = DateTime.UtcNow.AddSeconds(1);
        var pending = await db.ContactMessages.AsNoTracking()
            .Where(x => x.MailStatus == MailStatus.Pending && x.NextAttemptAt <= due)
            .OrderBy(x => x.NextAttemptAt).Take(10)
            .ToListAsync(cancellationToken);

        foreach (var message in pending)
        {
            // 直接更新欄位，不受後台同時標記已讀影響，避免重複寄送
            var row = db.ContactMessages.Where(x => x.Id == message.Id);
            var attempts = message.MailAttempts + 1;
            try
            {
                await sender.SendAsync(message, cancellationToken);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogWarning(e, "聯絡訊息 {MessageId} 第 {Attempt} 次寄信失敗", message.Id, attempts);
                var status = attempts > RetryDelays.Length ? MailStatus.Failed : MailStatus.Pending;
                var next = DateTime.UtcNow + RetryDelays[Math.Min(attempts, RetryDelays.Length) - 1];
                await row.ExecuteUpdateAsync(x => x
                    .SetProperty(m => m.MailStatus, status)
                    .SetProperty(m => m.MailAttempts, attempts)
                    .SetProperty(m => m.NextAttemptAt, next), cancellationToken);
                continue;
            }
            // 信已寄出，即使網站正在關閉也要記錄，避免重寄
            await row.ExecuteUpdateAsync(x => x
                .SetProperty(m => m.MailStatus, MailStatus.Sent)
                .SetProperty(m => m.MailAttempts, attempts)
                .SetProperty(m => m.SentAt, DateTime.UtcNow), CancellationToken.None);
        }
    }
}
