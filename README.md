# 個人履歷系統

換電腦或第一次接手，請先看[接手說明](docs/handover.md)。

| 資料夾 | 用途 |
|---|---|
| `idinvidal.Server` | .NET 10：公開 Web API（`Controllers/Api`）、管理後台 MVC（`Areas/Admin`）、EF Core（`Data`） |
| `idinvidal.Client` | Angular 21：公開前台，建置時預渲染成靜態 HTML |
| `idinvidal.Tests` | 後端測試 |
| `database` | 建表腳本 `schema.sql`、示範資料、唯讀登入設定 |
| `deploy` | 發佈、備份與還原測試腳本，以及 [IIS 部署說明](deploy/README.md) |
| `docs` | [接手說明](docs/handover.md)、[前台設計](docs/frontend-design.md)、[後端設計](docs/backend-design.md)、分享圖與架構圖原始檔 |
| `labs` | [SQL Server 效能實驗](labs/sql-performance/README.md)，與履歷系統各自獨立 |
| `tools` | PDF 字型處理工具 |

## 開發啟動

需要 .NET 10 SDK、Node 22.12 以上、本機 SQL Server。第一次先安裝：

```
dotnet tool restore
dotnet ef database update --project idinvidal.Server --context AppDbContext
powershell -ExecutionPolicy Bypass -File database/setup-public-login.ps1
dotnet run --project idinvidal.Server -- set-admin
cd idinvidal.Client
npm ci
```

之後開兩個終端機，都從根目錄執行：

```
dotnet run --project idinvidal.Server --launch-profile http
```
```
cd idinvidal.Client
npm start
```

- 前台：http://localhost:4200（`/api` 會轉送到後端）
- 後台：http://localhost:5213/admin（第一次登入需設定 MFA）
- API 文件：http://localhost:5213/swagger
- 健康檢查：http://localhost:5213/health

## 後台帳號

沒有註冊功能，帳號分兩種：

- **管理者**：只有一位，用以下指令建立。忘記密碼、遺失驗證器或被鎖定時，重新執行即可重設密碼並清除 MFA。
- **編輯者**：由管理者在後台「帳號管理」新增、停用或重設密碼。可維護履歷，不能管理帳號。第一次登入必須改掉臨時密碼。


```
dotnet run --project idinvidal.Server -- set-admin
```

## PDF 履歷

兩種版本都只收錄已公開的內容：

- **公開版**：訪客在前台下載（`/api/cv.pdf`），不含 Email、電話與公司真實名稱。
- **完整版**：登入後台，在「PDF 履歷」下載。會加入 Email；電話與公司真實名稱可自行選擇是否加入。

其他說明：

- 使用 [QuestPDF](https://www.questpdf.com/license/) Community License，適用於年收入低於 100 萬美元的個人與組織。
- 內嵌字型為修改過字元對應的 Noto Sans TC。更換字型時，需先用 `tools/fix-font-cmap.py` 處理，否則 PDF 中的文字可能無法搜尋。

## 聯絡表單

訊息先存入資料庫，再寄通知信到 `Smtp:To`。寄信失敗會重試 4 次，之後可在後台「聯絡訊息」手動重寄。沒有設定 `Smtp` 時只存入資料庫。訊息保存 365 天後自動刪除（`Contact:RetentionDays`）；修改天數時，也要修改聯絡頁的個人資料說明。

本機要測試寄信時，用 `dotnet user-secrets set --project idinvidal.Server "Smtp:Host" "..."` 設定 `Host`、`UserName`、`Password`、`From`、`To`。

## 上傳檔與日誌

工程文件、登入金鑰與日誌存在 `Storage:Path`，開發時是 `idinvidal.Server/App_Data`（不會提交到 Git）。

上傳的圖片會重新編碼為 WebP、移除拍攝地點等資訊，並產生小圖。

## 前台正式建置

部署時請直接使用 `deploy/publish.ps1`，它會一併建置前台與後端。本節說明單獨建置前台的方式。

搜尋引擎讀到的 HTML 是建置時從 API 取得的內容，因此建置時後端必須啟動。在 PowerShell 執行：

```
cd idinvidal.Client
$env:PRERENDER_API_URL = "http://localhost:5213"
$env:SITE_URL = "https://正式網址"
npm run build:site
```

- 訪客開啟網頁時會再向 API 取得最新內容，所以後台修改後前台立即更新；搜尋引擎看到的內容則要重新建置才會更新。
- 有任何一頁缺少內容時，建置會失敗。
- `/sitemap.xml` 與 `/robots.txt` 由後端產生，需設定 `Site:BaseUrl`（環境變數 `Site__BaseUrl`）。

## 資料庫

- 後台使用 `AppDbContext`（`DefaultConnection`，可讀寫）。
- 公開 API 只能使用 `PublicDbContext`（`PublicConnection`，唯讀帳號，只能讀 `pub` schema 的 View）。
- 唯讀帳號的密碼存在 User Secrets；正式環境請用環境變數 `ConnectionStrings__PublicConnection`。

想先看畫面，可用 SSMS 對 `idinvidal` 執行 `database/demo-data.sql` 匯入虛構的示範資料；資料庫已有內容時不會寫入。

修改資料表後：

```
dotnet ef migrations add <名稱> --project idinvidal.Server --context AppDbContext --output-dir Data/Migrations
dotnet ef database update --project idinvidal.Server --context AppDbContext
dotnet ef migrations script --idempotent --project idinvidal.Server --context AppDbContext -o database/schema.sql
```

## 測試

後端測試會在本機 SQL Server 建立暫時資料庫，結束後自動刪除。

```
dotnet test idinvidal.sln
cd idinvidal.Client
npm test -- --watch=false
```
