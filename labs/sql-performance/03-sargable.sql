-- 實驗二：條件寫法。統計 2025 年 6 月的訂單，兩種寫法使用同一個索引，結果相同。
-- 可重複執行。在 SSMS 按 Ctrl+M 開啟「包括實際執行計畫」。
USE SqlPerfLab;
GO
IF DB_NAME() <> N'SqlPerfLab' SET NOEXEC ON;
GO
SET NOCOUNT ON;
DROP INDEX IF EXISTS IX_Orders_Date ON dbo.Orders;
CREATE INDEX IX_Orders_Date ON dbo.Orders (OrderDate) INCLUDE (Amount);
GO
PRINT N'===== 優化前：對欄位使用函數，必須逐筆計算才能比對 =====';
SET STATISTICS IO, TIME ON;
SELECT COUNT(*) AS 筆數, SUM(Amount) AS 金額
FROM dbo.Orders
WHERE YEAR(OrderDate) = 2025 AND MONTH(OrderDate) = 6;
SET STATISTICS IO, TIME OFF;
GO
PRINT N'===== 優化後：改成日期範圍，直接定位到該月份 =====';
SET STATISTICS IO, TIME ON;
SELECT COUNT(*) AS 筆數, SUM(Amount) AS 金額
FROM dbo.Orders
WHERE OrderDate >= CAST('2025-06-01' AS datetime2(0)) AND OrderDate < CAST('2025-07-01' AS datetime2(0));
SET STATISTICS IO, TIME OFF;
GO
SET NOEXEC OFF;
