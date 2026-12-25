using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Controllers;

/// <summary>查詢操作紀錄，只能查看。</summary>
public class AuditLogsController(AppDbContext db) : AdminControllerBase
{
    private const int PageSize = 50;

    [HttpGet]
    public async Task<IActionResult> Index(AuditLogSearch search)
    {
        var query = db.AuditLogs.AsNoTracking();
        // 畫面使用伺服器的當地日期，資料庫儲存 UTC
        if (search.From is { } from)
        {
            var start = ToUtc(from);
            query = query.Where(x => x.OccurredAt >= start);
        }
        if (search.To is { } to && to < DateOnly.MaxValue)
        {
            var end = ToUtc(to.AddDays(1));
            query = query.Where(x => x.OccurredAt < end);
        }
        if (!string.IsNullOrEmpty(search.Type))
        {
            query = query.Where(x => x.EntityType == search.Type);
        }
        if (search.EntityId is { } id)
        {
            query = query.Where(x => x.EntityId == id);
        }
        if (search.Do is { } action)
        {
            query = query.Where(x => x.Action == action);
        }
        if (search.Keyword?.Trim() is { Length: > 0 } keyword)
        {
            query = query.Where(x => x.Title.Contains(keyword) || x.Actor.Contains(keyword));
        }

        search.Total = await query.CountAsync();
        search.PageCount = Math.Max(1, (search.Total + PageSize - 1) / PageSize);
        search.Page = Math.Clamp(search.Page, 1, search.PageCount);
        search.Items = await query.OrderByDescending(x => x.Id)
            .Skip((search.Page - 1) * PageSize).Take(PageSize).ToListAsync();
        return View(search);
    }

    private static DateTime ToUtc(DateOnly date) =>
        date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Local).ToUniversalTime();
}
