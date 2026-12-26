namespace SqlPerfLab;

/// <param name="Prepare">量測前執行，不計入時間。</param>
/// <param name="Sql">要量測的陳述式。</param>
public record Variant(string Label, string? Prepare, string Sql);

/// <param name="Rollback">寫入資料的實驗，每次量測後復原。</param>
public record Experiment(
    string Id, string Title, string Problem, string Cause, string Action, string Tradeoff,
    Variant Before, Variant After, bool Rollback = false);

public static class Experiments
{
    /// <summary>每種寫法開始前先移除所有實驗用的索引，避免互相影響。</summary>
    public const string Reset = """
        DROP INDEX IF EXISTS IX_Orders_Customer_Date ON dbo.Orders;
        DROP INDEX IF EXISTS IX_Orders_Date ON dbo.Orders;
        """;

    private const string CustomerIndex =
        "CREATE INDEX IX_Orders_Customer_Date\n    ON dbo.Orders (CustomerId, OrderDate) INCLUDE (Status, Amount);";

    private const string DateIndex = "CREATE INDEX IX_Orders_Date\n    ON dbo.Orders (OrderDate) INCLUDE (Amount);";

    private const string CustomerQuery = """
        SELECT Id, OrderDate, Status, Amount
        FROM dbo.Orders
        WHERE CustomerId = 1234
          AND OrderDate >= CAST('2025-01-01' AS datetime2(0))
        ORDER BY OrderDate;
        """;

    private const string InsertRows = """
        INSERT dbo.Orders (CustomerId, OrderDate, Status, Amount, Note)
        SELECT TOP (20000) CustomerId, OrderDate, Status, Amount, Note
        FROM dbo.Orders
        ORDER BY Id;
        """;

    public static readonly IReadOnlyList<Experiment> All =
    [
        new("index", "索引設計：查詢某位客戶的訂單",
            "從 100 萬筆訂單中，查詢一位客戶 2025 年之後的訂單。",
            "沒有合適的索引，資料庫必須讀完整張資料表才能找到少數幾筆。",
            "建立「客戶＋日期」複合索引：等號條件在前、範圍條件在後，並用 INCLUDE 帶入查詢需要的欄位，不必再回資料表取值。",
            "索引會占用空間，也會增加寫入成本，見下一個實驗。",
            new("沒有索引", null, CustomerQuery),
            new("複合索引", CustomerIndex, CustomerQuery)),

        new("index-cost", "索引的代價：新增 2 萬筆訂單",
            "索引讓查詢變快，但每次寫入都要一併維護索引。",
            "新資料的客戶編號是分散的，必須插入索引的許多不同位置。",
            "量測同一批新增在有無索引時的差異，每次量測後復原。",
            "寫入頻繁而很少查詢的資料表，不一定值得加這個索引。",
            new("沒有索引", null, InsertRows),
            new("有複合索引", CustomerIndex, InsertRows),
            Rollback: true),

        new("sargable", "條件寫法：統計某個月的訂單",
            "統計 2025 年 6 月的筆數與金額。日期欄位已有索引，查詢仍然要讀完整個索引。",
            "對欄位使用 YEAR、MONTH 函數，資料庫必須逐筆計算才能比對，無法直接定位。",
            "改成日期範圍條件。結束日期使用「小於下個月一日」，不會漏掉最後一天有時間的資料。",
            "沒有額外成本，兩種寫法使用同一個索引。",
            new("對欄位使用函數", DateIndex, """
                SELECT COUNT(*) AS Orders, SUM(Amount) AS Amount
                FROM dbo.Orders
                WHERE YEAR(OrderDate) = 2025
                  AND MONTH(OrderDate) = 6;
                """),
            new("日期範圍", DateIndex, """
                SELECT COUNT(*) AS Orders, SUM(Amount) AS Amount
                FROM dbo.Orders
                WHERE OrderDate >= CAST('2025-06-01' AS datetime2(0))
                  AND OrderDate <  CAST('2025-07-01' AS datetime2(0));
                """)),

        new("paging", "大量資料分頁：取得第 18,001 頁",
            "每頁 50 筆，越後面的頁數越慢。",
            "OFFSET 必須先讀過並略過前面 90 萬筆。",
            "記住上一頁最後一筆的編號，直接從該編號往下找。",
            "只能上一頁、下一頁，不能直接跳到指定頁；適合無限捲動或匯出，不適合需要頁碼的畫面。",
            new("OFFSET", null, """
                SELECT Id, CustomerId, OrderDate, Amount
                FROM dbo.Orders
                ORDER BY Id
                OFFSET 900000 ROWS
                FETCH NEXT 50 ROWS ONLY;
                """),
            new("依編號往下查", null, """
                SELECT TOP (50) Id, CustomerId, OrderDate, Amount
                FROM dbo.Orders
                WHERE Id > 900000 -- 上一頁最後一筆
                ORDER BY Id;
                """)),
    ];
}
