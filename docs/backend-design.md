# 後端設計

說明 `idinvidal.Server` 的架構、資料表、API、後台、權限與主要流程。公開網站的畫面見[前台設計](frontend-design.md)，決定的理由與待辦見[接手說明](handover.md)，安裝指令見 [README](../README.md)。

更新日期：2026-12-26。與程式碼不同時，以程式碼為準，並請更新本文。資料表的完整定義在 `database/schema.sql`。

## 架構

![系統架構圖](images/architecture.png)

後台、公開 API 與建置完成的前台由同一個 .NET 10 網站提供。核心設計是把「可讀寫」與「可公開」分成兩條路徑：

| | 後台 | 公開 API |
|---|---|---|
| 資料存取 | `AppDbContext` | `PublicDbContext` |
| 連線 | `DefaultConnection`，可讀寫 | `PublicConnection`，唯讀帳號 |
| 可讀範圍 | 所有資料表 | 只有 `pub` 的檢視 |

讀取公開內容的程式即使寫錯，資料庫也不會交出未公開的資料。唯一的例外是 `POST /api/contact`：它需要寫入訊息，因此使用 `AppDbContext`，但只新增，不讀取資料。

### 資料夾

| 資料夾 | 內容 |
|---|---|
| `Areas/Admin` | 後台：控制器、表單、服務、畫面、草稿轉換、JSON 匯入 |
| `Controllers/Api` | 公開 API |
| `Controllers` | 錯誤頁、`robots.txt`、`sitemap.xml` |
| `Data` | 資料表、設定、Migration、公開檢視 |
| `Services` | 公開內容的查詢，只使用 `PublicDbContext` |
| `Publishing` | 發布檢查與完成度檢查 |
| `Auditing` | 操作紀錄 |
| `Security` | 登入、帳號、權限、限流、`set-admin` 指令 |
| `Contact` | 聯絡訊息的寄信工作 |
| `Files` | 上傳檔與圖片處理 |
| `Pdf` | PDF 履歷與字型 |
| `Caching` | 公開內容的快取 |
| `Hosting` | 日誌、壓縮、安全標頭、提供前台檔案、頁面標題 |

### 主要套件

EF Core（SQL Server）、ASP.NET Core Identity、MailKit（寄信）、QRCoder（MFA 的 QR Code）、QuestPDF（PDF）、Serilog（日誌）、SkiaSharp（圖片）、Swagger UI（只在開發環境）。

### 請求處理順序

`Program.cs` 的順序有相依關係，調整前請先確認：

1. 請求日誌、安全標頭、壓縮（`/admin` 除外）
2. 錯誤頁與 HSTS（正式環境）、轉到 HTTPS
3. 靜態檔案、路由、CORS
4. `/api` 的錯誤改為 ProblemDetails JSON，必須在 CORS 之後
5. 限流、登入、權限、輸出快取
6. `/health`、API、後台
7. 前台頁面，必須在最後

## 資料庫

| Schema | 內容 |
|---|---|
| `dbo` | 履歷內容、聯絡訊息、操作紀錄、草稿 |
| `auth` | 登入帳號（Identity） |
| `pub` | 公開檢視，由 `public_reader` 角色讀取 |

### 共同欄位

大部分資料表都有 `Id`、`CreatedAt`、`UpdatedAt`（UTC，自動填入）與 `RowVersion`（偵測同時修改）。例外是 `ProjectSkill` 與 `AuditLog`。

有公開開關的內容繼承 `PublishableEntity`。`IsPublished` 只能由 `Publish()` 與 `Unpublish()` 改變，新資料預設不公開。

### 資料表

長度單位是字元。有「公開」標記的資料表含 `IsPublished`；除 `Profile`、`ContactMessage`、`AuditLog`、`ContentDraft` 與 `ProjectSkill` 外，都有 `SortOrder`。

| 資料表 | 公開 | 主要欄位 | 規則 |
|---|---|---|---|
| `Profile` | 儲存後立即公開 | 姓名 50、定位一句話 100、摘要 1000、所在地 50、GitHub 與 LinkedIn 網址 300；Email 254 與電話 30 不公開 | 只有一筆，`Id` 固定為 1 |
| `ProfileHighlight` | ✓ | 類型、標題 100、說明 500、佐證專案 | 類型：適合的職位 1、能帶來的價值 2、優點 3 |
| `Experience` | ✓ | 公司真實名稱 100（不公開）、公開名稱 100、職稱 100、起訖日期、工作內容 1000 | 結束日期不可早於開始日期 |
| `ExperienceAchievement` | 跟隨經歷 | 成果 500 | 隨經歷刪除 |
| `Project` | ✓ | 網址代稱 100、名稱 100、客戶名稱 100（不公開）、角色 100、摘要 300、問題與做法與成果各 2000、起訖日期、原始碼與展示與影片網址各 300、精選、所屬經歷 | 網址代稱不可重複 |
| `ProjectSkill` | 專案與技能都公開 | 專案、技能、使用說明 300 | 隨專案刪除；使用中的技能不可刪除 |
| `ProjectDocument` | ✓ | 專案、標題 100、說明 100、類型、檔名、儲存檔名、格式、大小 | 類型：需求文件 1、流程圖 2、測試證據 3、其他 4、系統畫面 5。系統畫面必須是圖片 |
| `ImprovementRecord` | ✓ | 專案、標題 100、日期、問題、原因、改善做法、驗證結果各 1000 | 沒有驗證結果不可公開 |
| `SkillCategory` | 跟隨技能 | 名稱 50 | 名稱不可重複；仍有技能時不可刪除 |
| `Skill` | ✓ | 名稱 50、分類、程度 1 到 3、開始使用年份 | 名稱不可重複 |
| `Education` | ✓ | 學校 100、科系 100、學位 50、起訖日期 | 結束日期可以是未來 |
| `Certification` | ✓ | 名稱 100、發證單位 100、取得與到期日期、查證網址 300 | 到期日期可空白 |
| `LanguageSkill` | ✓ | 語言 50、程度或成績 100 | 語言不可重複 |
| `ContactMessage` | 不公開 | 姓名 100、Email 254、訊息 4000、是否已讀、寄信狀態與次數 | 狀態：待寄 0、已寄 1、失敗 2 |
| `AuditLog` | 不公開 | 時間、操作者、動作、類別、編號、名稱、異動內容（JSON） | 動作：新增 1、修改 2、刪除 3；只新增 |
| `ContentDraft` | 不公開 | 類別、編號、開始編輯時的版本、內容（JSON） | 每筆既有資料只有一份草稿；後台尚未使用 |

類型、狀態與日期順序的限制同時寫在資料庫的檢查條件，不只靠程式。仍被其他資料使用的專案或經歷不可刪除，需先解除關聯。

技能的「程度」仍保存在資料庫，後台可以填寫，`/api/skills` 也會傳回，但網站與 PDF 都不顯示。

### 公開檢視

`pub` 檢視只包含可公開的欄位與已公開的資料：

- 文件與改進紀錄：本身與所屬專案都公開才會出現。
- 專案的所屬經歷、亮點的佐證專案：對方未公開時，關聯會變成空白。
- `Experience` 只提供公開名稱，沒有公司真實名稱。
- `ProjectDocument` 包含儲存檔名，只供伺服器讀檔，不可放入 API 的回應。

### 修改資料表

1. 修改 `Data/Entities` 與 `Data/Configurations`。
2. 新增 Migration，並重新產生 `database/schema.sql`（指令見 README）。
3. 在 `Auditing/AuditCatalog.cs` 登記新欄位，否則測試會失敗。發布檢查也依這份清單找出要檢查的文字。
4. 需要公開時，修改 `pub` 檢視、`PublicViews.cs`、`PublicDtos.cs` 與 `PublicContentService.cs`。
5. 不公開的文字欄位要加入 `PublishChecker.PrivateFields`。

## 公開 API

| 方法與網址 | 內容 | 快取 |
|---|---|---|
| `GET /api/profile` | 個人資料、適合的職位、價值與優點 | 5 分鐘 |
| `GET /api/experiences` | 工作經歷、成果、相關專案 | 5 分鐘 |
| `GET /api/projects` | 專案列表，含縮圖與技能名稱 | 5 分鐘 |
| `GET /api/projects/{slug}` | 專案內容、技能說明、改進紀錄、文件 | 5 分鐘 |
| `GET /api/skills` | 技能分類、技能、佐證專案 | 5 分鐘 |
| `GET /api/qualifications` | 學歷、證照、語言 | 5 分鐘 |
| `GET /api/cv.pdf` | 公開版 PDF，每個 IP 每分鐘 20 次 | 5 分鐘 |
| `GET /api/documents/{id}?width=800` | 工程文件；圖片可指定寬度 800 或 1280 | 不快取 |
| `POST /api/contact` | 送出聯絡訊息，每個 IP 每 10 分鐘 5 次 | 不快取 |
| `GET /api/status` | 確認 API 可連線 | |
| `GET /robots.txt`、`/sitemap.xml` | 搜尋引擎使用；`sitemap.xml` 需設定 `Site:BaseUrl` | 5 分鐘 |
| `GET /health` | 兩個資料庫連線的狀態 | |

- 沒有資料時回傳 404，輸入錯誤 400，次數過多 429，格式都是 ProblemDetails。
- 專案列表的順序為：精選、排序、開始日期（新到舊）。
- 縮圖是第一張公開的系統畫面。
- 回應欄位定義在 `Dtos/PublicDtos.cs`，前台的型別在 `core/models.ts`，需一起修改。
- 開發環境可在 `/swagger` 查看與試用。

## 後台

### 後台畫面

使用 MVC 與 Bootstrap 5.3，樣式在 `wwwroot/css/site.css`，共用行為在 `wwwroot/js/site.js` 與 `validation.js`。

| 分組 | 功能 | 內容 |
|---|---|---|
| | 總覽 | 未讀訊息、寄信失敗、可能外洩、內容提醒、履歷完成度、未公開的內容 |
| | 聯絡訊息 | 最近 200 則，可重寄通知信或刪除 |
| | 發布檢查 | 檢查所有已公開的內容 |
| 履歷內容 | 個人資料、適合度與優點、經歷、專案、技能、技能分類、學歷、證照、語言 | 新增、修改、刪除與公開 |
| 專案佐證 | 工程文件、改進紀錄 | 同上；文件可在公開前預覽 |
| 工具 | PDF 履歷 | 可選擇加入電話、公司真實名稱與專案數量（0 到 20） |
| 工具 | 操作紀錄 | 依日期、類別、動作與關鍵字查詢，每頁 50 筆 |
| 工具 | 帳號管理 | 只有管理者看得到 |

畫面規則：

- 寬度 768px 以上顯示固定側邊欄；較窄時收成抽屜，表格改為逐筆卡片。
- 長表單分區，儲存按鈕固定在下方，必填欄位自動加上 `*`。
- 即時顯示字數，離開前提醒尚未儲存的修改。
- 送出後顯示處理中，並防止重複送出。刪除前會先確認。
- 後台只有淺色配色。

### 權限

| 功能 | 編輯者 | 管理者 |
|---|---|---|
| 維護履歷內容、訊息、PDF、操作紀錄 | ✓ | ✓ |
| 管理帳號 | | ✓ |

- 管理者只有一位，由 `set-admin` 指令建立或重設；後台不能停用或重設管理者。
- 編輯者由管理者新增。系統產生臨時密碼並只顯示一次，第一次登入必須更換。
- 所有人都必須設定手機驗證器（MFA）。啟用時提供 10 組復原碼，只顯示一次。

### 登入規則

- 密碼至少 12 個字元，其中至少 5 種不同字元。
- 連續錯誤 5 次鎖定 15 分鐘；每個 IP 每分鐘最多嘗試 10 次。
- 錯誤訊息不透露帳號是否存在。
- 閒置 2 小時後需重新登入。停用帳號或重設密碼後，已登入的畫面最多 1 分鐘內失效。

### 儲存流程

`ContentService<TEntity, TForm>` 是所有列表型內容的共用流程，各內容只需定義查詢與欄位對應。個人資料只有一筆，由 `ProfileService` 處理，沒有公開切換。

1. 去除文字前後的空白並驗證表單，密碼不去除空白。
2. 將表單寫入資料，並比對 `RowVersion`。
3. 要公開時，檢查是否符合條件，例如改進紀錄必須有驗證結果。
4. 處理上傳檔。
5. 檢查公開文字是否含有不公開的資料。有疑慮時退回，勾選確認後才能儲存。
6. 在同一個交易寫入內容與操作紀錄。
7. 清除公開快取。上傳檔更換成功時刪除舊檔，失敗時刪除新檔。

同時修改、名稱重複與資料仍被使用等錯誤，會轉成表單上的訊息。

### 發布檢查

`PublishChecker` 檢查已公開的內容：

- **可能外洩**：文字含有公司真實名稱、客戶名稱、Email 或電話。公司名稱會去掉「股份有限公司」等字再比對。公開名稱已使用真名的公司不列入。
- **提醒**：檔案遺失、所屬專案未公開、優點沒有佐證專案、技能沒有公開專案使用等。

它無法辨識圖片與 PDF 內的文字，上傳前需自行確認。

`CompletenessChecker` 則列出可以再補充的內容，例如成果沒有數字、專案沒有佐證。這只是建議，不影響公開。

新增提醒規則時，繼承 `PublishRule<T>` 並在 `AddPublishChecks` 註冊。

### 操作紀錄

`AppDbContext.SaveChangesAsync` 自動記錄每次異動的欄位、修改前後的值與操作者。紀錄保存當時的名稱，資料刪除後仍可辨識。

- 只能使用 `SaveChangesAsync`。`ExecuteUpdate` 與 `ExecuteDelete` 不會留下紀錄，不可用於履歷內容。
- 帳號異動由 `AccountService` 記錄，不記錄密碼。
- 聯絡訊息只記錄刪除，不保存訪客資料。
- 正式環境的資料庫帳號不能修改或刪除操作紀錄（`deploy/setup-logins.sql`）。

## 其他流程

### 快取與前台頁面

後台儲存後，會立即清除 API 快取，並更新 `App_Data/content-changed.txt` 的時間。

訪客開啟頁面時，`Hosting/ClientApp.cs` 比較這個時間與 HTML 的建置時間：

| 情況 | 送出的內容 |
|---|---|
| 建置後沒有異動 | 預渲染的完整 HTML |
| 建置後有異動，或專案是後來新增 | 沒有內文的 HTML，並由 `PageMetadata` 填入標題與描述；內文由瀏覽器載入 |
| 頁面不存在或專案未公開 | 相同的 HTML，狀態碼 404，並標示不收錄 |

資料庫超過 3 秒沒有回應時，送出未填標題的 HTML。

### 上傳檔與圖片

- 接受 PDF、PNG、JPEG 與 WebP，最大 10 MB。以檔案開頭的內容判斷格式，不看副檔名。
- 圖片重新編碼為 WebP、轉正並移除附加資訊，再產生 800 與 1280 像素寬的小圖。單邊上限 10,000 像素，總計 2,500 萬像素。
- 截圖優先使用無損壓縮，照片使用品質 90，小圖使用品質 85。
- 檔案存在 `Storage:Path` 的 `uploads`，檔名由系統產生。
- 加入圖片處理之前上傳的圖片沒有小圖，會送出原圖；重新上傳後才會產生。

### PDF 履歷

A4 單欄純文字，方便履歷篩選系統讀取。順序為：姓名與聯絡方式、適合的職位、價值與優點、工作經歷、代表專案、技能、學歷、證照、語言。

公開版由 `PublicCvPdfService` 產生，只使用公開資料，固定 3 個專案。完整版由 `CvPdfService` 加入 Email 與選擇的項目，只能在後台下載。公開版的服務不可注入 `AppDbContext`。

### 聯絡訊息

1. 檢查欄位。隱藏欄位有內容時視為自動程式，回應成功但不儲存。
2. 存入資料庫並通知背景工作。
3. 寄信失敗時，在 1 分鐘、5 分鐘、30 分鐘與 2 小時後重試，之後標示為失敗，可在後台重寄。
4. 超過 365 天的訊息自動刪除。

信件的回覆地址是訪客的 Email，直接回覆即可。連線一律加密。

## 安全設定

- 後台表單都有防偽權杖，頁面不快取也不壓縮。
- 所有回應都有 `nosniff`、`Referrer-Policy` 與內容安全政策，並禁止其他網站嵌入。
- 登入 Cookie 在正式環境只透過 HTTPS 傳送。
- 登入金鑰以 Windows DPAPI 加密，不能移到其他電腦使用。
- 上傳檔不接受 SVG 與 HTML，因為可以夾帶程式。

## 設定

| 設定 | 用途 | 預設 |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | 後台連線 | 必填 |
| `ConnectionStrings:PublicConnection` | 公開 API 連線 | 必填 |
| `Site:BaseUrl` | 正式網址，用於 canonical、`sitemap.xml` 與分享圖 | 空白 |
| `Storage:Path` | 上傳檔、金鑰與日誌的位置 | `App_Data` |
| `Client:Path` | 前台檔案的位置 | `client` |
| `Contact:RetentionDays` | 訊息保存天數 | 365 |
| `Smtp:*` | 寄信設定，空白時不寄信 | 空白 |
| `Cors:AllowedOrigins` | 可跨網域呼叫 API 的網址 | 無；開發環境為 `http://localhost:4200` |
| `Logs:ToFile` | 是否寫入日誌檔 | 是 |

密碼只放在 User Secrets、環境變數或 `appsettings.Production.json`，不可提交到 Git。日誌每天一個檔案，保留 31 天。

## 測試

`idinvidal.Tests` 使用 xUnit。使用 `DatabaseFixture` 的測試會在本機 SQL Server 建立暫時資料庫，結束後刪除，不會碰到開發資料庫。可用環境變數 `IDINVIDAL_TEST_SQLSERVER` 指定其他伺服器。

| 範圍 | 測試檔 |
|---|---|
| 公開 API 不外洩資料 | `PublicDataLeakTests`、`PublicApiTests` |
| 資料庫限制與 Migration | `SchemaRuleTests` |
| 登入、帳號與權限 | `AdminLoginTests`、`AccountManagementTests` |
| 後台儲存、公開與上傳 | `AdminContentTests`、`ContentServiceTests`、`EvidenceTests`、`EntityBehaviorTests` |
| 發布檢查 | `PublishCheckTests`、`PublishRuleTests` |
| 操作紀錄 | `AuditLogTests` |
| 前台頁面、標題與壓縮 | `ClientAppTests`、`PageMetadataTests`、`CompressionTests` |
| 圖片與 PDF | `ImageProcessorTests`、`CvDocumentTests`、`PdfTests` |
| 聯絡表單 | `ContactTests` |
| 草稿轉換與 JSON 匯入 | `DraftContentTests`、`ResumeFileReaderTests` |

最近的修改只跑過不需要資料庫的測試，詳見接手說明的待辦。

## 尚未完成的部分

### 草稿自動儲存

已完成：資料表 `ContentDraft`、`DraftContent`（表單與 JSON 互轉）、`site.js` 的 `autosave`。

還缺少：

- 儲存草稿的後台網址。成功時回傳 `draftId` 與 `draftVersion`；草稿已在別處修改或發布時回傳 409。
- 表單上的 `data-draft-url`、`DraftId`、`DraftVersion` 與 `[data-draft-status]`。
- 開啟表單時還原草稿。
- 發布或刪除資料時一併刪除草稿，因為資料庫沒有設定關聯。

草稿不含上傳檔、版本與「確認可以公開」的勾選。

### JSON 匯入

已完成：格式（`ResumeFile`）、讀取與檢查（`ResumeFileReader`）、範例（`resume-example.json`）。

還缺少：上傳頁面與寫入資料庫。匯入檔不能指定公開，匯入的內容應維持未公開。個人資料沒有公開開關，寫入後會立即公開，因此建議只在尚未建立時匯入。
