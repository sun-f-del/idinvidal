using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using idinvidal.Server.Publishing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Controllers;

/// <summary>總覽：列出需要處理的事項。</summary>
public class HomeController(AppDbContext db, PublishChecker checker, CompletenessChecker completeness) : AdminControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        List<DraftCount> drafts =
        [
            await CountAsync("Experiences", "經歷", db.Experiences),
            await CountAsync("Projects", "專案", db.Projects),
            await CountAsync("Documents", "工程文件", db.ProjectDocuments),
            await CountAsync("Improvements", "改進紀錄", db.ImprovementRecords),
            await CountAsync("Skills", "技能", db.Skills),
            await CountAsync("Highlights", "適合度與優點", db.ProfileHighlights),
            await CountAsync("Educations", "學歷", db.Educations),
            await CountAsync("Certifications", "證照", db.Certifications),
            await CountAsync("Languages", "語言", db.LanguageSkills),
        ];
        return View(new OverviewModel(
            await db.Profiles.AnyAsync(cancellationToken),
            await db.ContactMessages.CountAsync(x => !x.IsRead, cancellationToken),
            await db.ContactMessages.CountAsync(x => x.MailStatus == MailStatus.Failed, cancellationToken),
            [.. drafts.Where(x => x.Count > 0)],
            await checker.CheckAllAsync(cancellationToken),
            await completeness.CheckAsync(cancellationToken)));

        async Task<DraftCount> CountAsync<T>(string controller, string label, IQueryable<T> items) where T : class, IPublishable =>
            new(controller, label, await items.CountAsync(x => !x.IsPublished, cancellationToken));
    }
}
