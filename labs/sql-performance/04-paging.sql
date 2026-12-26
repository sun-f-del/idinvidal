-- 實驗三：大量資料分頁。每頁 50 筆，取第 18,001 頁，兩種寫法結果相同。
-- 可重複執行。在 SSMS 按 Ctrl+M 開啟「包括實際執行計畫」。
USE SqlPerfLab;
GO
IF DB_NAME() <> N'SqlPerfLab' SET NOEXEC ON;
GO
SET NOCOUNT ON;
GO
PRINT N'===== 優化前：OFFSET 必須先讀過前面 90 萬筆 =====';
SET STATISTICS IO, TIME ON;
SELECT Id, CustomerId, OrderDate, Amount
FROM dbo.Orders
ORDER BY Id
OFFSET 900000 ROWS FETCH NEXT 50 ROWS ONLY;
SET STATISTICS IO, TIME OFF;
GO
PRINT N'===== 優化後：從上一頁最後的編號往下找 =====';
-- 代價：只能上一頁、下一頁，不能直接跳到指定頁
DECLARE @lastId int = (SELECT Id FROM dbo.Orders ORDER BY Id OFFSET 899999 ROWS FETCH NEXT 1 ROWS ONLY);
SET STATISTICS IO, TIME ON;
SELECT TOP (50) Id, CustomerId, OrderDate, Amount
FROM dbo.Orders
WHERE Id > @lastId
ORDER BY Id;
SET STATISTICS IO, TIME OFF;
GO
SET NOEXEC OFF;
