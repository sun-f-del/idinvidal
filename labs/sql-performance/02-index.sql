-- 實驗一：索引設計。查詢某位客戶 2025 年之後的訂單。
-- 可重複執行。在 SSMS 按 Ctrl+M 開啟「包括實際執行計畫」。
USE SqlPerfLab;
GO
IF DB_NAME() <> N'SqlPerfLab' SET NOEXEC ON;
GO
SET NOCOUNT ON;
DROP INDEX IF EXISTS IX_Orders_Customer_Date ON dbo.Orders;
DROP INDEX IF EXISTS IX_Orders_Date ON dbo.Orders; -- 實驗二的索引，會影響新增成本
GO
PRINT N'===== 優化前：沒有合適的索引 =====';
SET STATISTICS IO, TIME ON;
SELECT Id, OrderDate, Status, Amount
FROM dbo.Orders
WHERE CustomerId = 1234 AND OrderDate >= CAST('2025-01-01' AS datetime2(0))
ORDER BY OrderDate;
SET STATISTICS IO, TIME OFF;
GO
PRINT N'===== 代價：優化前新增 2 萬筆（結束後復原） =====';
BEGIN TRANSACTION;
SET STATISTICS IO, TIME ON;
INSERT dbo.Orders (CustomerId, OrderDate, Status, Amount, Note)
SELECT TOP (20000) CustomerId, OrderDate, Status, Amount, Note FROM dbo.Orders ORDER BY Id;
SET STATISTICS IO, TIME OFF;
ROLLBACK;
GO
-- 等號條件的欄位在前，範圍條件的欄位在後；INCLUDE 讓查詢不必再回資料表取值
CREATE INDEX IX_Orders_Customer_Date ON dbo.Orders (CustomerId, OrderDate) INCLUDE (Status, Amount);
GO
PRINT N'===== 優化後：複合索引 =====';
SET STATISTICS IO, TIME ON;
SELECT Id, OrderDate, Status, Amount
FROM dbo.Orders
WHERE CustomerId = 1234 AND OrderDate >= CAST('2025-01-01' AS datetime2(0))
ORDER BY OrderDate;
SET STATISTICS IO, TIME OFF;
GO
PRINT N'===== 代價：優化後新增 2 萬筆（結束後復原） =====';
BEGIN TRANSACTION;
SET STATISTICS IO, TIME ON;
INSERT dbo.Orders (CustomerId, OrderDate, Status, Amount, Note)
SELECT TOP (20000) CustomerId, OrderDate, Status, Amount, Note FROM dbo.Orders ORDER BY Id;
SET STATISTICS IO, TIME OFF;
ROLLBACK;
GO
SELECT i.name AS 索引, SUM(s.used_page_count) * 8 / 1024 AS 大小MB
FROM sys.dm_db_partition_stats AS s
JOIN sys.indexes AS i ON i.object_id = s.object_id AND i.index_id = s.index_id
WHERE s.object_id = OBJECT_ID(N'dbo.Orders')
GROUP BY i.name;
GO
SET NOEXEC OFF;
