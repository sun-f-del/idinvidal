using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.ViewComponents;

/// <summary>後台側邊選單，每一頁都顯示未讀訊息數。</summary>
public class AdminMenuViewComponent(AppDbContext db) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync() =>
        View(new AdminMenuModel(await db.ContactMessages.CountAsync(x => !x.IsRead)));
}
