using idinvidal.Server.Data.Entities;

namespace idinvidal.Server.Auditing;

/// <param name="Reference">欄位為外部鍵時，所參照的類別。紀錄會保存其名稱，而不是編號。</param>
public record AuditField(string Name, string Label, Type? Reference = null);

/// <param name="TitleField">用來辨識這筆資料的欄位。</param>
public record AuditType(string Label, string TitleField, AuditField[] Fields);

/// <summary>需要留下操作紀錄的內容與欄位名稱。新增實體或欄位時必須在此登記，否則測試會失敗。</summary>
public static class AuditCatalog
{
    /// <summary>系統自動維護、不需記錄的欄位。</summary>
    public static readonly string[] IgnoredFields =
        [nameof(EntityBase.Id), nameof(EntityBase.CreatedAt), nameof(EntityBase.UpdatedAt), nameof(EntityBase.RowVersion)];

    // 一對多的內容併入主資料，以整份清單比較
    public const string AchievementsField = "Achievements";
    public const string SkillsField = "ProjectSkills";
    public const string JobLinkProjectsField = "Projects";

    private static readonly AuditField Sort = new("SortOrder", "排序");
    private static readonly AuditField Published = new("IsPublished", "公開");
    private static readonly AuditField StartDate = new("StartDate", "開始日期");
    private static readonly AuditField EndDate = new("EndDate", "結束日期");
    private static readonly AuditField Project = new("ProjectId", "專案", typeof(Project));

    public static readonly IReadOnlyDictionary<Type, AuditType> Types = new Dictionary<Type, AuditType>
    {
        [typeof(Profile)] = new("個人資料", "FullName",
        [
            new("FullName", "姓名"), new("Headline", "定位一句話"), new("Summary", "摘要"), new("Story", "個人故事／動機"),
            new("Keywords", "SEO 關鍵字"), new("Email", "Email"), new("Phone", "電話"), new("Location", "所在地"),
            new("GitHubUrl", "GitHub 網址"), new("LinkedInUrl", "LinkedIn 網址"),
        ]),
        [typeof(Experience)] = new("工作經歷", "CompanyName",
        [
            new("CompanyName", "公司真實名稱"), new("DisplayName", "公開顯示名稱"), new("JobTitle", "職稱"), StartDate, EndDate,
            new("Summary", "工作內容"), new(AchievementsField, "成果"), Sort, Published,
        ]),
        [typeof(Project)] = new("專案", "Title",
        [
            new("Title", "專案名稱"), new("Slug", "網址代稱"), new("ClientName", "客戶名稱"), new("Role", "擔任角色"),
            new("Summary", "摘要"), new("Problem", "問題"), new("Solution", "做法"), new("Result", "成果"),
            new("Reflection", "反思"), StartDate, EndDate,
            new("RepoUrl", "原始碼網址"), new("DemoUrl", "展示網址"), new("VideoUrl", "影片網址"),
            new("ExperienceId", "所屬經歷", typeof(Experience)),
            new(SkillsField, "使用技能"), new("IsFeatured", "精選"), Sort, Published,
        ]),
        [typeof(ProjectDocument)] = new("工程文件", "Title",
        [
            Project, new("Title", "標題"), new("Description", "說明"), new("Kind", "類型"), new("FileName", "檔名"), new("SizeBytes", "檔案大小（位元組）"),
            new("ContentType", "檔案格式"), new("StoredName", "檔案識別碼"), Sort, Published,
        ]),
        [typeof(ImprovementRecord)] = new("改進紀錄", "Title",
        [
            Project, new("Title", "標題"), new("RecordedDate", "日期"), new("Problem", "問題"), new("Cause", "原因"),
            new("Action", "改善做法"), new("Verification", "驗證方式與結果"), Sort, Published,
        ]),
        [typeof(Skill)] = new("技能", "Name",
        [
            new("Name", "技能名稱"), new("CategoryId", "分類", typeof(SkillCategory)), new("Level", "程度"),
            new("StartedYear", "開始使用年份"), Sort, Published,
        ]),
        [typeof(SkillCategory)] = new("技能分類", "Name", [new("Name", "分類名稱"), Sort]),
        [typeof(ProfileHighlight)] = new("適合度與優點", "Title",
        [
            new("Type", "類型"), new("Title", "標題"), new("Description", "說明"),
            new("ProjectId", "佐證專案", typeof(Project)), Sort, Published,
        ]),
        [typeof(Education)] = new("學歷", "School",
            [new("School", "學校"), new("Major", "科系"), new("Degree", "學位"), StartDate, EndDate, Sort, Published]),
        [typeof(Certification)] = new("證照", "Name",
        [
            new("Name", "證照名稱"), new("Issuer", "發證單位"), new("IssuedDate", "發證日期"), new("ExpiryDate", "到期日期"),
            new("CredentialUrl", "查證網址"), Sort, Published,
        ]),
        [typeof(LanguageSkill)] = new("語言", "Name", [new("Name", "語言"), new("Level", "程度"), Sort, Published]),
        [typeof(ExperienceNote)] = new("經歷素材", "Title",
        [
            new("Title", "標題"), new("RecordedDate", "日期"), new("Content", "內容"), new("Tags", "標籤"),
            new("ProjectId", "相關專案", typeof(Project)),
        ]),
        [typeof(JobLink)] = new("職缺連結", "Label",
        [
            new("Slug", "網址代稱"), new("Label", "名稱"), new("HeadlineOverride", "定位一句話（覆蓋）"),
            new(JobLinkProjectsField, "精選專案順序"),
        ]),
        [typeof(QualityCheck)] = new("品質檢查紀錄", "Summary",
        [
            new("Category", "類別"), new("Status", "狀態"), new("Summary", "摘要"),
            new("DetailUrl", "參考連結"), new("RanOn", "日期"),
        ]),
        // 只記錄管理者的刪除，且不保存訪客個資
        [typeof(ContactMessage)] = new("聯絡訊息", "Id", []),
    };

    /// <summary>後台帳號。由 AccountService 自行寫入紀錄，不記錄密碼內容。</summary>
    public const string AccountType = "Account";

    private static readonly Dictionary<string, AuditType> ByName = new(Types.ToDictionary(x => x.Key.Name, x => x.Value))
    {
        [AccountType] = new("帳號", "Email", [new("Status", "狀態"), new("Password", "密碼"), new("Mfa", "手機驗證器")]),
    };

    /// <summary>所有會出現在操作紀錄的類別與顯示名稱。</summary>
    public static IEnumerable<(string Name, string Label)> Labels => ByName.Select(x => (x.Key, x.Value.Label));

    public static string TypeLabel(string entityType) => ByName.GetValueOrDefault(entityType)?.Label ?? entityType;

    public static string FieldLabel(string entityType, string field) =>
        ByName.GetValueOrDefault(entityType)?.Fields.FirstOrDefault(x => x.Name == field)?.Label ?? field;
}
