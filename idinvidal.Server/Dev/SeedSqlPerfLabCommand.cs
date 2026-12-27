using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using idinvidal.Server.Files;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Dev;

/// <summary>
/// 指令 seed-sql-perf-lab：把 labs/sql-performance 的實驗結果（真實數字，見 content.md／results.json）
/// 整理成專案、技能與改進紀錄寫入資料庫。內容先以未公開狀態建立，請在後台確認無誤後再逐一公開。
/// 可安全重複執行：專案已存在時不會做任何變更。
/// </summary>
public static class SeedSqlPerfLabCommand
{
    public const string Name = "seed-sql-perf-lab";

    private const string Slug = "sql-performance-lab";

    public static async Task<int> RunAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var files = scope.ServiceProvider.GetRequiredService<UploadStore>();

        if (await db.Projects.AnyAsync(x => x.Slug == Slug))
        {
            Console.WriteLine("專案已存在，未做任何變更。");
            return 0;
        }

        var imagesDir = FindImagesDirectory();
        if (imagesDir is null)
        {
            Console.WriteLine("找不到 labs/sql-performance/images，請確認在專案目錄下執行。");
            return 1;
        }

        var category = await db.SkillCategories.SingleOrDefaultAsync(x => x.Name == "資料庫");
        if (category is null)
        {
            category = new SkillCategory { Name = "資料庫", SortOrder = 4 };
            db.SkillCategories.Add(category);
        }

        // 程度：了解；刻意不公開，只做為下方專案的使用技能佐證，不出現在技能頁與 PDF
        var skill = new Skill { Category = category, Name = "SQL Server 效能調校", Level = SkillLevel.Basic, SortOrder = 1 };

        var project = new Project
        {
            Slug = Slug,
            Title = "SQL Server 查詢效能調校實驗",
            Role = "個人研究",
            Summary = "自製的小型實驗系統，以 100 萬筆模擬訂單，比較索引、條件寫法與分頁方式調整前後的讀取量、時間與執行計畫，並量測索引對寫入的代價。",
            Problem = "資料量增加後，同樣的查詢可能明顯變慢。這個實驗要回答三件事：慢在哪裡、怎麼改，以及改善要付出什麼代價。",
            Solution = "使用 ASP.NET Core 與 SQL Server 製作可重複執行的實驗頁面。每種寫法先暖身一次，再執行 5 次取中位數；另外收集邏輯讀取與實際執行計畫，並比對前後的查詢結果是否一致。資料全部由程式產生，不含真實資料。",
            Result = "複合索引：邏輯讀取由 16,812 頁變為 3 頁，時間由 33 ms 變為不到 1 ms。\n"
                + "日期範圍條件：邏輯讀取由 3,109 頁變為 89 頁，時間由 370 ms 變為 14 ms。\n"
                + "依編號分頁：邏輯讀取由 15,032 頁變為 4 頁，時間由 313 ms 變為不到 1 ms。\n"
                + "索引的代價：新增 2 萬筆時，邏輯讀取由 5,974 頁變為 69,739 頁，時間由 224 ms 變為 524 ms。\n"
                + "以上為本機測試結果，不包含磁碟讀取，也不代表正式環境的流量。",
            StartDate = new DateOnly(2026, 12, 26),
            EndDate = new DateOnly(2026, 12, 26),
            IsFeatured = false,
            SortOrder = 100,
            RepoUrl = "https://github.com/sun-f-del/idinvidal/tree/main/labs/sql-performance",
        };
        db.Add(project);
        db.Add(new ProjectSkill
        {
            Project = project, Skill = skill,
            EvidenceNote = "以執行計畫和邏輯讀取，比較索引、條件寫法與分頁方式",
        });

        db.AddRange(
            new ImprovementRecord
            {
                Project = project, SortOrder = 1, RecordedDate = new DateOnly(2026, 12, 26),
                Title = "用複合索引避免讀取整張資料表",
                Problem = "從 100 萬筆訂單查詢一位客戶 2025 年之後的訂單，只有 23 筆，卻讀完整張資料表。",
                Cause = "沒有合適的索引，資料庫只能逐筆比對。",
                Action = "建立「客戶＋日期」複合索引：等號條件在前、範圍條件在後，並用 INCLUDE 帶入查詢需要的欄位，不必再回資料表取值。",
                Verification = "以 100 萬筆模擬資料，暖身一次後執行 5 次取中位數。邏輯讀取由 16,812 頁變為 3 頁，時間由 33 ms 變為不到 1 ms。"
                    + "代價：同一個索引讓新增 2 萬筆的邏輯讀取由 5,974 頁變為 69,739 頁，時間由 224 ms 變為 524 ms，因此寫入頻繁而很少查詢的資料表不一定適合。",
            },
            new ImprovementRecord
            {
                Project = project, SortOrder = 2, RecordedDate = new DateOnly(2026, 12, 26),
                Title = "改寫日期條件，讓索引可以直接定位",
                Problem = "統計某個月的訂單時，日期欄位已有索引，仍然讀完整個索引。",
                Cause = "條件對欄位使用 YEAR、MONTH 函數，資料庫必須逐筆計算才能比對。",
                Action = "改成日期範圍條件，結束日期使用「小於下個月一日」，避免漏掉最後一天有時間的資料。",
                Verification = "以 100 萬筆模擬資料，暖身一次後執行 5 次取中位數。邏輯讀取由 3,109 頁變為 89 頁，時間由 370 ms 變為 14 ms。兩種寫法的筆數與金額一致。",
            },
            new ImprovementRecord
            {
                Project = project, SortOrder = 3, RecordedDate = new DateOnly(2026, 12, 26),
                Title = "依編號分頁，避免越後面的頁數越慢",
                Problem = "每頁 50 筆，取得第 18,001 頁時明顯變慢。",
                Cause = "OFFSET 必須先讀過並略過前面 90 萬筆。",
                Action = "記住上一頁最後一筆的編號，直接從該編號往下找。",
                Verification = "以 100 萬筆模擬資料，暖身一次後執行 5 次取中位數。邏輯讀取由 15,032 頁變為 4 頁，時間由 313 ms 變為不到 1 ms。兩種寫法取得的 50 筆一致。"
                    + "限制：不能直接跳到指定頁，適合無限捲動或匯出，不適合需要頁碼的畫面。",
            });

        foreach (var (file, title, description, sortOrder) in new[]
        {
            ("index.png", "索引設計", "建立複合索引後，不必再讀取整張資料表", 1),
            ("index-cost.png", "索引的代價", "同一個索引會增加新增資料時的讀取量與時間", 2),
            ("sargable.png", "條件寫法", "同一個索引，改用日期範圍後可以直接定位", 3),
            ("paging.png", "大量資料分頁", "依上一頁最後的編號往下查，不必略過前面 90 萬筆", 4),
        })
        {
            await using var source = File.OpenRead(Path.Combine(imagesDir, file));
            if (ImageProcessor.Process(source) is not { } image)
            {
                Console.WriteLine($"{file} 處理失敗，略過。");
                continue;
            }
            var stored = await files.SaveAsync(image);
            var document = new ProjectDocument
            {
                Project = project, Title = title, Description = description,
                Kind = DocumentKind.Screenshot, SortOrder = sortOrder,
            };
            document.AttachFile(Path.GetFileNameWithoutExtension(file) + ".webp", stored, "image/webp", image.Full.Length);
            db.Add(document);
        }

        await db.SaveChangesAsync();
        Console.WriteLine("已建立專案、技能、改進紀錄與系統畫面（皆未公開），請在後台確認後逐一公開。");
        return 0;
    }

    private static string? FindImagesDirectory()
    {
        foreach (var candidate in new[]
        {
            Path.Combine(Directory.GetCurrentDirectory(), "..", "labs", "sql-performance", "images"),
            Path.Combine(Directory.GetCurrentDirectory(), "labs", "sql-performance", "images"),
        })
        {
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
        }
        return null;
    }
}
