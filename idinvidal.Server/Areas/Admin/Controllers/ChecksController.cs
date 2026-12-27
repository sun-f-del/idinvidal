using idinvidal.Server.Publishing;
using Microsoft.AspNetCore.Mvc;

namespace idinvidal.Server.Areas.Admin.Controllers;

/// <summary>發布檢查：檢查所有已公開的內容。</summary>
public class ChecksController(PublishChecker checker, LinkChecker linkChecker) : AdminControllerBase
{
    /// <summary>各類內容的編輯頁所在的控制器。</summary>
    public static readonly IReadOnlyDictionary<string, string> Editors = new Dictionary<string, string>
    {
        ["Profile"] = "Profile", ["Experience"] = "Experiences", ["Project"] = "Projects", ["ProjectDocument"] = "Documents",
        ["ImprovementRecord"] = "Improvements", ["Skill"] = "Skills", ["SkillCategory"] = "SkillCategories",
        ["ProfileHighlight"] = "Highlights", ["Education"] = "Educations", ["Certification"] = "Certifications",
        ["LanguageSkill"] = "Languages",
    };

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await checker.CheckAllAsync(cancellationToken));

    /// <summary>逐一打開填寫過的外部連結，可能要等幾秒才有結果，因此不放進 Index 自動執行。</summary>
    [HttpGet]
    public async Task<IActionResult> Links(CancellationToken cancellationToken) =>
        View(await linkChecker.CheckAsync(cancellationToken));
}
