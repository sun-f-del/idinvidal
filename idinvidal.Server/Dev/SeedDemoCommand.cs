using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Dev;

/// <summary>
/// 指令 seed-demo：灌入假資料，方便預覽前台設計與動畫效果。只在本機開發用，看完就可以把這個檔案跟
/// Program.cs 裡的呼叫一起刪掉，或改用後台手動清除、重新輸入正式資料。
/// </summary>
public static class SeedDemoCommand
{
    public const string Name = "seed-demo";

    public static async Task<int> RunAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (await db.Profiles.FindAsync(Profile.SingletonId) is not null)
        {
            return await AddMissingExtrasAsync(db);
        }

        var profile = new Profile
        {
            Id = Profile.SingletonId,
            FullName = "陳大文",
            Headline = "專注後端與前端整合的全端工程師",
            Summary = "五年全端開發經驗，專長 ASP.NET Core 與 Angular，擅長把複雜需求拆解成可維護的系統，重視效能與使用者體驗。",
            Location = "台北市",
            GitHubUrl = "https://github.com/demo-user",
            LinkedInUrl = "https://www.linkedin.com/in/demo-user",
            Email = "demo@example.com",
            Phone = "0912-345-678",
        };
        db.Profiles.Add(profile);

        var expA = new Experience
        {
            CompanyName = "示範科技股份有限公司",
            DisplayName = "某電商公司",
            JobTitle = "資深後端工程師",
            StartDate = new DateOnly(2022, 1, 1),
            EndDate = null,
            Summary = "負責訂單與金流系統的後端開發與維運，帶領 3 人團隊。",
            SortOrder = 1,
        };
        expA.ReplaceAchievements([
            "將訂單查詢 API 回應時間從 1.2 秒降到 200 毫秒",
            "導入自動化測試，部署前的回歸測試時間減少 70%",
        ]);
        expA.Publish();

        var expB = new Experience
        {
            CompanyName = "範例數位有限公司",
            DisplayName = "某新創公司",
            JobTitle = "全端工程師",
            StartDate = new DateOnly(2019, 7, 1),
            EndDate = new DateOnly(2021, 12, 31),
            Summary = "從 0 到 1 打造公司內部管理系統，涵蓋前後端開發。",
            SortOrder = 2,
        };
        expB.ReplaceAchievements([
            "建立內部管理系統，取代原本的 Excel 作業流程",
            "重構資料庫結構，報表產製時間從 10 分鐘降到 30 秒",
        ]);
        expB.Publish();
        db.Experiences.AddRange(expA, expB);

        Skill AddSkill(SkillCategory category, string name, SkillLevel level, short? startedYear)
        {
            var skill = new Skill { Category = category, Name = name, Level = level, StartedYear = startedYear, SortOrder = category.Skills.Count + 1 };
            skill.Publish();
            category.Skills.Add(skill);
            return skill;
        }

        var backend = new SkillCategory { Name = "後端", SortOrder = 1 };
        var csharp = AddSkill(backend, "C#", SkillLevel.Expert, 2018);
        var aspnet = AddSkill(backend, "ASP.NET Core", SkillLevel.Expert, 2019);
        var sqlServer = AddSkill(backend, "SQL Server", SkillLevel.Expert, 2019);

        var frontend = new SkillCategory { Name = "前端", SortOrder = 2 };
        var angular = AddSkill(frontend, "Angular", SkillLevel.Proficient, 2022);
        var typescript = AddSkill(frontend, "TypeScript", SkillLevel.Proficient, 2021);
        AddSkill(frontend, "Bootstrap", SkillLevel.Proficient, 2023);

        var devops = new SkillCategory { Name = "維運與工具", SortOrder = 3 };
        var git = AddSkill(devops, "Git", SkillLevel.Expert, 2017);
        var docker = AddSkill(devops, "Docker", SkillLevel.Proficient, 2021);
        AddSkill(devops, "Azure", SkillLevel.Basic, 2022);
        db.SkillCategories.AddRange(backend, frontend, devops);

        Project MakeProject(
            string slug, string title, Experience? experience, string role, string summary,
            string problem, string solution, string result, string reflection, DateOnly start, DateOnly? end, bool featured, int sortOrder)
        {
            var project = new Project
            {
                Slug = slug,
                Title = title,
                Experience = experience,
                Role = role,
                Summary = summary,
                Problem = problem,
                Solution = solution,
                Result = result,
                Reflection = reflection,
                StartDate = start,
                EndDate = end,
                IsFeatured = featured,
                SortOrder = sortOrder,
            };
            var improvement = new ImprovementRecord
            {
                Project = project,
                Title = $"{title}上線後的調整",
                RecordedDate = (end ?? start).AddMonths(1),
                Problem = "上線後觀察到的實際狀況與影響範圍。",
                Cause = "追查到的根本原因。",
                Action = "實際採取的修正措施。",
                Verification = "修正後持續觀察一週，相關指標恢復正常。",
                SortOrder = 1,
            };
            improvement.Publish();
            db.ImprovementRecords.Add(improvement);
            return project;
        }

        var orderSystem = MakeProject(
            "order-system-revamp", "訂單系統改版", expA, "後端主導",
            "重新設計訂單處理流程，提升查詢效能與系統穩定度。",
            "訂單量成長後，查詢頁面在尖峰時段經常逾時，客服接到大量抱怨。",
            "拆分讀寫資料庫、重建索引，並將常用查詢改為非同步快取。",
            "尖峰時段查詢時間從平均 1.2 秒降到 200 毫秒，逾時狀況消失。",
            "一開始只重建索引，效果有限；後來才發現是讀寫爭用，拆分讀寫庫才是關鍵。重做的話會先量測讀寫比例，再決定方案，而不是先猜。",
            new DateOnly(2023, 1, 1), new DateOnly(2023, 8, 31), featured: true, sortOrder: 1);

        var crm = MakeProject(
            "internal-crm", "內部客戶管理系統", expB, "全端開發",
            "取代原本分散在多份 Excel 的客戶資料，建立統一管理系統。",
            "客戶資料散落在業務各自的 Excel 檔案，版本常常對不起來。",
            "設計共用資料庫與權限制度，並用 Angular 建立操作介面。",
            "業務平均每天省下約 1 小時整理資料的時間。",
            "權限制度一開始設計得太細，導致維護成本過高；後來簡化成角色制才好維護。重做的話會先訪談業務實際的使用情境，而不是先設計完整的權限矩陣。",
            new DateOnly(2020, 3, 1), new DateOnly(2021, 2, 28), featured: true, sortOrder: 2);

        var dashboard = MakeProject(
            "realtime-dashboard", "即時營運儀表板", null, "個人專案",
            "整合多個系統的數據，提供管理層即時觀察營運狀況的畫面。",
            "各系統的報表各自為政，管理層要等隔天才看得到前一天的數字。",
            "用背景服務定期彙整資料，前端以圖表呈現關鍵指標。",
            "管理層可以即時掌握狀況，決策不用再等隔天的報表。",
            "背景服務一開始用固定排程，資料量變大後常常來不及跑完；後來改成事件觸發才解決。重做的話會先確認資料量的成長趨勢，再決定要不要排程。",
            new DateOnly(2024, 2, 1), new DateOnly(2024, 5, 31), featured: false, sortOrder: 3);

        var pipeline = MakeProject(
            "ci-pipeline", "自動化部署流程", null, "DevOps",
            "建立自動化測試與部署流程，減少人工部署造成的疏漏。",
            "部署都靠手動執行腳本，偶爾會漏掉步驟導致上線出錯。",
            "導入容器化與 CI/CD 流程，部署前自動跑完整測試。",
            "部署失誤歸零，部署時間從 40 分鐘降到 8 分鐘。",
            "一開始把所有測試都塞進同一個階段，導致每次部署都要等很久；後來拆成平行階段才縮短時間。重做的話會從一開始就設計成平行執行。",
            new DateOnly(2023, 9, 1), null, featured: false, sortOrder: 4);

        db.Projects.AddRange(orderSystem, crm, dashboard, pipeline);

        // 這幾個分類/技能都還沒存檔，Id 都是 0，所以用物件關聯而不是 SetSkills(id)
        db.ProjectSkills.AddRange(
            new ProjectSkill { Project = orderSystem, Skill = aspnet, EvidenceNote = "重構查詢與交易邏輯" },
            new ProjectSkill { Project = orderSystem, Skill = sqlServer, EvidenceNote = "索引設計與讀寫分離" },
            new ProjectSkill { Project = crm, Skill = angular, EvidenceNote = "建立操作介面與表單驗證" },
            new ProjectSkill { Project = crm, Skill = csharp, EvidenceNote = "後端 API 與權限控管" },
            new ProjectSkill { Project = dashboard, Skill = typescript, EvidenceNote = "前端圖表與型別定義" },
            new ProjectSkill { Project = dashboard, Skill = docker, EvidenceNote = "背景服務容器化部署" },
            new ProjectSkill { Project = pipeline, Skill = docker, EvidenceNote = "建立容器映像檔" },
            new ProjectSkill { Project = pipeline, Skill = git, EvidenceNote = "分支策略與版本管理" });

        foreach (var project in new[] { orderSystem, crm, dashboard, pipeline })
        {
            project.Publish();
        }

        var highlights = new[]
        {
            new ProfileHighlight
            {
                Type = HighlightType.SuitableRole, Title = "後端工程師",
                Description = "熟悉 ASP.NET Core 與 SQL Server，能獨立負責系統的設計與維運。", SortOrder = 1,
            },
            new ProfileHighlight
            {
                Type = HighlightType.Value, Title = "能快速定位系統瓶頸",
                Description = "擅長用數據找出效能問題的根本原因，而不是憑感覺猜測。", SortOrder = 2,
            },
            new ProfileHighlight
            {
                Type = HighlightType.Strength, Title = "重視驗證與自動化測試",
                Description = "修改前後都會用實際數據確認效果，降低回歸風險。", Project = orderSystem, SortOrder = 3,
            },
        };
        foreach (var highlight in highlights)
        {
            highlight.Publish();
        }
        db.ProfileHighlights.AddRange(highlights);

        var education = new Education
        {
            School = "示範大學", Major = "資訊工程系", Degree = "學士",
            StartDate = new DateOnly(2015, 9, 1), EndDate = new DateOnly(2019, 6, 30), SortOrder = 1,
        };
        education.Publish();
        db.Educations.Add(education);

        var certification = new Certification
        {
            Name = "AWS Certified Developer – Associate", Issuer = "Amazon Web Services",
            IssuedDate = new DateOnly(2022, 5, 1), ExpiryDate = null, SortOrder = 1,
        };
        certification.Publish();
        db.Certifications.Add(certification);

        var languages = new[]
        {
            new LanguageSkill { Name = "英文", Level = "TOEIC 850", SortOrder = 1 },
            new LanguageSkill { Name = "日文", Level = "JLPT N3", SortOrder = 2 },
        };
        foreach (var language in languages)
        {
            language.Publish();
        }
        db.LanguageSkills.AddRange(languages);

        AddNotesAndJobLinks(db, orderSystem, crm, dashboard, pipeline);

        await db.SaveChangesAsync();
        Console.WriteLine("假資料已寫入。");
        return 0;
    }

    /// <summary>給已經手動輸入過正式資料、但還沒有經歷素材／職缺連結示範資料的環境用，只補這兩個新功能的資料。</summary>
    private static async Task<int> AddMissingExtrasAsync(AppDbContext db)
    {
        if (await db.ExperienceNotes.AnyAsync() || await db.JobLinks.AnyAsync())
        {
            Console.WriteLine("已經有資料，為避免重複或覆蓋，未做任何變更。");
            return 1;
        }

        var projects = await db.Projects.ToDictionaryAsync(x => x.Slug);
        var orderSystem = projects.GetValueOrDefault("order-system-revamp");
        var crm = projects.GetValueOrDefault("internal-crm");
        var dashboard = projects.GetValueOrDefault("realtime-dashboard");
        var pipeline = projects.GetValueOrDefault("ci-pipeline");
        if (orderSystem is null || crm is null || dashboard is null || pipeline is null)
        {
            Console.WriteLine("找不到示範專案，無法補上經歷素材／職缺連結的示範資料。");
            return 1;
        }

        AddNotesAndJobLinks(db, orderSystem, crm, dashboard, pipeline);

        await db.SaveChangesAsync();
        Console.WriteLine("已補上經歷素材與職缺連結的示範資料。");
        return 0;
    }

    private static void AddNotesAndJobLinks(AppDbContext db, Project orderSystem, Project crm, Project dashboard, Project pipeline)
    {
        var notes = new[]
        {
            new ExperienceNote
            {
                Title = "訂單查詢逾時的排查過程", RecordedDate = new DateOnly(2023, 3, 10),
                Content = "尖峰時段客服回報查詢頁逾時。先用執行計畫確認是不是索引問題，發現其實是讀寫爭用，" +
                          "改成讀寫分離後才解決，單靠加索引沒有用。",
                Tags = "效能,除錯", Project = orderSystem,
            },
            new ExperienceNote
            {
                Title = "跟主管意見不合的一次溝通", RecordedDate = new DateOnly(2020, 9, 5),
                Content = "權限制度設計得太細，主管覺得維護成本太高，我原本想堅持完整的權限矩陣。" +
                          "後來用實際維護工時的估算說服自己，改成角色制，上線後確實比較好維護。",
                Tags = "衝突,取捨", Project = crm,
            },
            new ExperienceNote
            {
                Title = "部署失敗的緊急處理", RecordedDate = new DateOnly(2023, 10, 20),
                Content = "CI 流程上線第一週就遇到一次部署中斷，當下先手動回滾到上一版，" +
                          "事後才發現是測試階段沒有設逾時，卡住的測試讓整條流水線卡死。",
                Tags = "失敗,除錯", Project = pipeline,
            },
        };
        db.ExperienceNotes.AddRange(notes);

        var backendLink = new JobLink { Slug = "backend-a", Label = "示範：投後端職缺用", HeadlineOverride = "專注後端效能與穩定度的工程師" };
        var fullstackLink = new JobLink { Slug = "fullstack-b", Label = "示範：投全端職缺用", HeadlineOverride = "從前端到後端都能獨立開發的全端工程師" };
        db.JobLinks.AddRange(backendLink, fullstackLink);
        db.JobLinkProjects.AddRange(
            new JobLinkProject { JobLink = backendLink, Project = orderSystem, SortOrder = 0 },
            new JobLinkProject { JobLink = backendLink, Project = pipeline, SortOrder = 1 },
            new JobLinkProject { JobLink = fullstackLink, Project = crm, SortOrder = 0 },
            new JobLinkProject { JobLink = fullstackLink, Project = dashboard, SortOrder = 1 });
    }
}
