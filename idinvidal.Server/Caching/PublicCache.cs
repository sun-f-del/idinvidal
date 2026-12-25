using Microsoft.AspNetCore.OutputCaching;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace idinvidal.Server.Caching;

public static class PublicCache
{
    public const string Policy = "public";
    public const string Tag = "public";
}

/// <summary>後台儲存資料後清除公開 API 的快取，讓前台立即看到新內容。</summary>
public class PublicCacheInvalidator(IOutputCacheStore store) : SaveChangesInterceptor
{
    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        await store.EvictByTagAsync(PublicCache.Tag, cancellationToken);
        return result;
    }
}
