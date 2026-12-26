using System.ComponentModel.DataAnnotations;
using idinvidal.Server.Areas.Admin.Models;
using static idinvidal.Server.Areas.Admin.Models.FormMessages;

namespace idinvidal.Server.Areas.Admin.Import;

/// <summary>
/// 匯入檔的內容，格式範例見 resume-example.json。欄位與後台表單相同，沿用同一套驗證。
/// 資料之間以名稱或網址代稱關聯，順序就是檔案中的順序。沒有公開欄位：匯入的內容一律不公開。
/// </summary>
public class ResumeFile
{
    public ProfileForm? Profile { get; set; }
    public List<ExperienceImport> Experiences { get; set; } = [];
    public List<SkillCategoryImport> SkillCategories { get; set; } = [];
    public List<ProjectImport> Projects { get; set; } = [];
    public List<HighlightImport> Highlights { get; set; } = [];
    public List<EducationForm> Educations { get; set; } = [];
    public List<CertificationForm> Certifications { get; set; } = [];
    public List<LanguageForm> Languages { get; set; } = [];
}

public class ExperienceImport : ExperienceForm
{
    /// <summary>每項一筆，取代表單中一行一項的文字。</summary>
    public new List<string> Achievements { get; set; } = [];
}

public class SkillCategoryImport : SkillCategoryForm
{
    public List<SkillForm> Skills { get; set; } = [];
}

public class ProjectImport : ProjectForm
{
    /// <summary>所屬經歷的公司真實名稱。</summary>
    public string? Experience { get; set; }

    public new List<ProjectSkillImport> Skills { get; set; } = [];
    public List<ImprovementForm> Improvements { get; set; } = [];
}

public class ProjectSkillImport
{
    [Display(Name = "技能名稱"), Required(ErrorMessage = Required)]
    public string Name { get; set; } = "";

    [Display(Name = "使用說明"), StringLength(300, ErrorMessage = MaxLength)]
    public string? EvidenceNote { get; set; }
}

public class HighlightImport : HighlightForm
{
    /// <summary>佐證專案的網址代稱。</summary>
    public string? Project { get; set; }
}
