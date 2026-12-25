-- 正式環境的資料庫帳號。先建立資料庫 idinvidal 並執行 database/schema.sql，再用 SSMS 執行本檔。
-- 執行前替換 @password，執行後不要把密碼存回本檔。可重複執行，會重設公開帳號的密碼。
USE idinvidal;

DECLARE @password nvarchar(128) = N'<請換成強密碼>';
DECLARE @appPool sysname = N'IIS APPPOOL\idinvidal'; -- IIS 應用程式集區的名稱

IF @password LIKE N'<%' THROW 50000, N'請先替換 @password。', 1;

DECLARE @sql nvarchar(max);

-- 後台：使用應用程式集區的 Windows 身分，不需要密碼。只能讀寫資料，不能修改資料表結構
IF SUSER_ID(@appPool) IS NULL
BEGIN
    SET @sql = N'CREATE LOGIN ' + QUOTENAME(@appPool) + N' FROM WINDOWS';
    EXEC (@sql);
END;
IF USER_ID(@appPool) IS NULL
BEGIN
    SET @sql = N'CREATE USER ' + QUOTENAME(@appPool) + N' FOR LOGIN ' + QUOTENAME(@appPool);
    EXEC (@sql);
END;
SET @sql = N'ALTER ROLE db_datareader ADD MEMBER ' + QUOTENAME(@appPool)
         + N'; ALTER ROLE db_datawriter ADD MEMBER ' + QUOTENAME(@appPool);
EXEC (@sql);
-- 操作紀錄只能新增，網站不能修改或刪除
SET @sql = N'DENY UPDATE, DELETE ON dbo.AuditLog TO ' + QUOTENAME(@appPool);
EXEC (@sql);

-- 公開 API：只能讀取 pub schema 的 View
SET @sql = CASE WHEN SUSER_ID(N'idinvidal_public') IS NULL THEN N'CREATE' ELSE N'ALTER' END
         + N' LOGIN idinvidal_public WITH PASSWORD = ' + QUOTENAME(@password, '''');
EXEC (@sql);
IF USER_ID(N'idinvidal_public') IS NULL
    CREATE USER idinvidal_public FOR LOGIN idinvidal_public;
ALTER ROLE public_reader ADD MEMBER idinvidal_public;
