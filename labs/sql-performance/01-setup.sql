-- 建立實驗資料庫 SqlPerfLab：2 萬個客戶、100 萬筆模擬訂單。約使用數百 MB。
-- 資料由公式產生，每次建立的內容都相同，不含任何真實資料。
IF DB_ID(N'SqlPerfLab') IS NOT NULL
BEGIN
    PRINT N'SqlPerfLab 已經存在，沒有做任何變更。要重建請先執行 99-cleanup.sql。';
    SET NOEXEC ON;
END;
GO
CREATE DATABASE SqlPerfLab;
GO
ALTER DATABASE SqlPerfLab SET RECOVERY SIMPLE;
GO
USE SqlPerfLab;
GO
IF DB_NAME() <> N'SqlPerfLab' SET NOEXEC ON;
GO
CREATE TABLE dbo.Orders
(
    Id         int IDENTITY NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
    CustomerId int           NOT NULL,
    OrderDate  datetime2(0)  NOT NULL,
    Status     tinyint       NOT NULL,
    Amount     decimal(10, 2) NOT NULL,
    Note       nchar(50)     NOT NULL -- 模擬訂單的其他欄位，讓每筆資料有合理的大小
);
GO
SET NOCOUNT ON;
WITH Numbers AS
(
    SELECT TOP (1000000) CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS int) AS N
    FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b
)
INSERT dbo.Orders WITH (TABLOCK) (CustomerId, OrderDate, Status, Amount, Note)
SELECT CAST(ABS(CAST(CAST(HASHBYTES('MD5', CONCAT('customer', N)) AS binary(4)) AS bigint)) % 20000 AS int) + 1,
       DATEADD(SECOND, N * 94, CAST('2023-01-01' AS datetime2(0))), -- 平均分布在約三年內
       N % 5 + 1,
       CAST(N % 100000 AS decimal(10, 2)) / 10 + 100,
       CONCAT(N'模擬訂單 ', N)
FROM Numbers
ORDER BY N;
GO
UPDATE STATISTICS dbo.Orders WITH FULLSCAN;
SELECT COUNT(*) AS 訂單筆數, COUNT(DISTINCT CustomerId) AS 客戶數, MIN(OrderDate) AS 最早, MAX(OrderDate) AS 最晚 FROM dbo.Orders;
SELECT @@VERSION AS 資料庫版本;
GO
SET NOEXEC OFF;
