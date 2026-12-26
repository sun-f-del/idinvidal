# 部署到 IIS

前台、後台與 API 是同一個網站、同一個網域。以下以這些路徑為例：

| 路徑 | 內容 |
|---|---|
| `D:\idinvidal\site` | 網站程式，每次部署都會覆蓋 |
| `D:\idinvidal\data` | 上傳檔、登入金鑰、日誌，部署時不可覆蓋 |
| `D:\idinvidal\backup` | 備份 |

## 第一次安裝

1. **安裝軟體**：IIS、[.NET 10 Hosting Bundle](https://dotnet.microsoft.com/download/dotnet/10.0)（在 IIS 之後安裝）、SQL Server。SQL Server 需啟用「SQL Server 及 Windows 驗證模式」，公開 API 的帳號才能登入。
2. **建立 IIS 網站**：名稱與應用程式集區都用 `idinvidal`，集區的 .NET CLR 版本選「沒有 Managed 程式碼」。集區的「啟動模式」設為 `AlwaysRunning`、「閒置逾時」設為 `0`，寄信失敗時才會按時重試。
3. **設定目錄權限**：
   ```
   icacls D:\idinvidal\site /grant "IIS AppPool\idinvidal:(OI)(CI)RX"
   icacls D:\idinvidal\data /grant "IIS AppPool\idinvidal:(OI)(CI)M"
   icacls D:\idinvidal\backup /grant "NT Service\MSSQLSERVER:(OI)(CI)M"
   ```
   SQL Server Express 的服務帳號是 `NT Service\MSSQL$SQLEXPRESS`。`data` 與 `backup` 含有訪客個資，請移除一般使用者的讀取權限。
4. **建立資料庫**：在 SSMS 建立資料庫 `idinvidal`，對它執行 `database/schema.sql`，再依檔案內的說明執行 `deploy/setup-logins.sql`。
5. **建立設定檔** `D:\idinvidal\site\appsettings.Production.json`。這個檔案含有密碼，不可提交到 Git：
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Server=localhost;Database=idinvidal;Trusted_Connection=True;TrustServerCertificate=True",
       "PublicConnection": "Server=localhost;Database=idinvidal;User Id=idinvidal_public;Password=密碼;TrustServerCertificate=True"
     },
     "AllowedHosts": "example.com",
     "Site": { "BaseUrl": "https://example.com" },
     "Storage": { "Path": "D:\\idinvidal\\data" },
     "Smtp": {
       "Host": "smtp.example.com",
       "Port": 587,
       "UserName": "帳號",
       "Password": "密碼",
       "From": "寄件地址",
       "To": "收件信箱"
     }
   }
   ```
   SQL Server Express 的 `Server` 是 `localhost\SQLEXPRESS`。
6. **設定 HTTPS**：綁定憑證（可用 [win-acme](https://www.win-acme.com/) 申請免費憑證），並保留 80 埠，網站會自動轉到 HTTPS。
7. **部署程式**（見下一節），然後在 `D:\idinvidal\site` 以可存取資料庫的系統管理員身分執行 `.\idinvidal.Server.exe set-admin` 建立後台帳號。
8. **確認壓縮**：網站程式會自行壓縮文字內容，IIS 不需另外設定，WebP 圖片也不需新增 MIME 類型。`curl.exe -s -o NUL -D - -H "Accept-Encoding: br" https://example.com/` 的結果應包含 `Content-Encoding: br`。
9. **檢查**：`/health` 顯示 `Healthy`；登入 `/admin` 並設定 MFA；從 `/contact` 送出一則訊息，確認收到通知信。
10. **設定備份**（見「備份與還原」）。

## 部署新版本

1. 在開發電腦產生網站。前台的 HTML 內容來自 `-ApiUrl`，第一次用本機後端，上線後改用正式網址（可省略）：
   ```
   .\deploy\publish.ps1 -SiteUrl https://example.com -ApiUrl http://localhost:5213
   ```
2. 資料表有異動時，先備份，再對正式資料庫執行 `database/schema.sql`。它只會套用尚未執行過的部分。接著重新執行 `deploy/setup-logins.sql`，套用新資料表的權限（例如操作紀錄不可修改或刪除）；`@password` 請填 `appsettings.Production.json` 中 `PublicConnection` 目前的密碼，否則公開 API 會無法連線。
3. 複製到主機。`app_offline.htm` 會讓網站暫停並釋放檔案：
   ```
   New-Item D:\idinvidal\site\app_offline.htm -Value "網站更新中，請稍後再試。" -Force
   robocopy publish D:\idinvidal\site /MIR /XF appsettings.Production.json app_offline.htm
   Remove-Item D:\idinvidal\site\app_offline.htm
   ```

在後台修改內容後，訪客會立即看到新內容，不需要重新部署。但在重新部署之前，網站會改送不含內文的 HTML，由瀏覽器載入資料，以免送出已撤下的內容。這段期間各頁的標題、描述與結構化資料仍是最新的（需設定 `Site:BaseUrl`），但不執行 JavaScript 的搜尋引擎讀不到內文，所以大幅修改後請重新產生並部署。

## 備份與還原

`backup.ps1` 備份資料庫與上傳檔，並刪除 30 天前的備份。用工作排程器每天執行，執行帳號需要資料庫的備份權限與 `data` 的讀取權限：

```
powershell -NoProfile -ExecutionPolicy Bypass -File D:\idinvidal\tools\backup.ps1 -StoragePath D:\idinvidal\data -Destination D:\idinvidal\backup
```

- SQL Server Express 請加上 `-Server localhost\SQLEXPRESS`。
- 備份與網站在同一台主機上，主機故障時會一起遺失。請再複製一份到其他地方，並加密保存。
- 建議每個月用 `restore-test.ps1 -BackupFile <檔案.bak>` 確認備份可以還原。它使用暫時的資料庫，不影響正式資料。

正式還原：停止網站，用 SSMS 還原 `.bak`，把同名的 `-files.zip` 解壓縮到 `data\uploads`，再啟動網站。還原到另一台主機時，需重新執行 `setup-logins.sql`，並重新產生網站，以免送出與還原後資料不符的 HTML。

## 查問題

- 日誌在 `data\logs`，每天一個檔案，保留 31 天，每行是一筆 JSON。
- 網站無法啟動時，查看 Windows 事件檢視器的「應用程式」記錄。
- 後台帳號被鎖定、忘記密碼或遺失驗證器時，重新執行 `set-admin`。
