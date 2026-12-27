using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Areas.Admin.Services;
using idinvidal.Server.Data.Entities;
using Microsoft.AspNetCore.Mvc;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class NotesController(NoteService service) : ContentControllerBase<ExperienceNote, NoteForm>(service)
{
    protected override string ItemName => "經歷素材";

    // 這類內容只給自己看，前台沒有對應頁面
    protected override string PublicPath => "";

    protected override Task<string?> GetPublicPathAsync(ExperienceNote entity) => Task.FromResult<string?>(null);

    /// <summary>可依題型／標籤篩選，面試前調出相關素材。</summary>
    [HttpGet]
    public override async Task<IActionResult> Index()
    {
        var tag = Request.Query["tag"].ToString();
        ViewData["Tag"] = tag;
        return View(await service.GetListAsync(string.IsNullOrWhiteSpace(tag) ? null : tag));
    }
}
