using idinvidal.Server.Data.Entities;
using idinvidal.Server.Files;
using Microsoft.AspNetCore.OutputCaching;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace idinvidal.Server.Caching;

public static class PublicCache
{
    public const string Policy = "public";
    public const string PdfPolicy = "public-pdf";
    public const string Tag = "public";
}

/// <summary>
/// 後台儲存履歷內容後，清除公開 API 的快取並記錄異動時間，讓前台立即看到新內容。
/// 登入紀錄與聯絡訊息不屬於公開內容，不觸發。每個 DbContext 使用各自的實例。
/// </summary>
public class PublicCacheInvalidator(IOutputCacheStore store, AppStorage storage) : SaveChangesInterceptor, IDbTransactionInterceptor
{
    private bool _contentChanged;

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        _contentChanged = eventData.Context!.ChangeTracker.Entries().Any(entry =>
            entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
            && entry.Entity is ProjectSkill or (EntityBase and not ContactMessage));
        return ValueTask.FromResult(result);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        // 在交易中時等到提交後才清除，否則前台可能又把舊內容存入快取
        if (eventData.Context!.Database.CurrentTransaction is null)
        {
            await InvalidateAsync(cancellationToken);
        }
        return result;
    }

    public Task TransactionCommittedAsync(
        DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default) =>
        InvalidateAsync(cancellationToken);

    private async Task InvalidateAsync(CancellationToken cancellationToken)
    {
        if (_contentChanged)
        {
            _contentChanged = false;
            storage.MarkContentChanged();
            await store.EvictByTagAsync(PublicCache.Tag, cancellationToken);
        }
    }
}
