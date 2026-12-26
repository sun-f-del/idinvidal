# 接手說明

給在新電腦上接續開發的人。環境安裝與日常指令見 [README](../README.md)，上線見 [IIS 部署說明](../deploy/README.md)。本文記錄設計決定、目前進度與待辦。

完整設計另見：

- [前台設計](frontend-design.md)：頁面、版面、顏色、元件、SEO 與無障礙。
- [後端設計](backend-design.md)：架構、資料表、API、後台、權限與主要流程。

更新日期：2026-12-26

## 在新電腦開始

最新內容在 `feature/audit-log-and-frontend`，`main` 是較舊的版本。

```
git clone https://github.com/sun-f-del/idinvidal.git
cd idinvidal
git switch feature/audit-log-and-frontend
```

接著依 README 的「開發啟動」安裝。資料庫由 Migration 從頭建立，唯讀登入與管理者帳號也要在新電腦重新建立。

- **先設定提交身分**：在專案內執行 `git config user.name` 與 `git config user.email`，否則會使用該電腦的全域設定。歷史已改寫過一次作者資訊，不要把舊電腦或備份檔中的舊提交合併回來。
- **Windows 路徑大小寫**：在 `idinvidal.Client` 執行 `ng` 或 `npm test` 出現奇怪的模組錯誤時，確認目前路徑的大小寫與實際資料夾相同，例如 `C:\YuhongProgram`。

### Git 裡沒有的東西

| 項目 | 新電腦的處理方式 |
|---|---|
| 資料庫內容 | 不在 Git。效能實驗的內容依 [content.md](../labs/sql-performance/content.md) 重新輸入；其他內容需從舊電腦備份還原 |
| 上傳的檔案、登入金鑰、日誌（`App_Data`） | 圖片原稿在 `labs/sql-performance/images`，從後台重新上傳。登入金鑰綁定原本的電腦，會自動重新產生 |
| 密碼（User Secrets、`appsettings.Production.json`） | 重新設定，不可提交 |
| `node_modules`、`bin`、`obj`、`dist` | 由 `npm ci` 與建置重新產生 |

要搬移整個資料庫時，用 `deploy/backup.ps1` 備份，再以隨身碟等方式帶到新電腦。備份檔含有帳號與訪客個資，不可放進 Git。還原後重新執行 `database/setup-public-login.ps1` 與 `set-admin`。

## 設計規格

以下是最常用的規則，完整內容見[前台設計](frontend-design.md)。樣式集中在 `idinvidal.Client/src/styles.scss`，各頁只放自己的版面。

| 項目 | 規則 |
|---|---|
| 間距 | 只用 0.25、0.5、0.75、1、1.5、2.5、4rem |
| 圓角 | 一律 4px |
| 顏色 | 只用 `:root` 的變數，深色模式在同一處定義；主色 `#0b7a78`，文字與框線用較深的 `#095e5c` |
| 字型 | 系統字型，內文 16px；使用者可切換為 125% 或 150% |
| 按鈕 | 高度至少 44px；分實心、外框（`.outline`）、內文用（`.small`）。每個畫面只有一個實心主要按鈕 |
| 動畫 | 只有 0.15 秒的顏色變化與等待動畫；使用者要求減少動態時停用。沒有捲動出現的效果 |
| 滑過效果 | 必須包在 `@media (hover: hover)`，觸控裝置才不會殘留 |
| 版面 | 內容寬度 64rem，左欄標題、右欄內容（`.entry`）；窄畫面以容器查詢改為單欄 |
| 無障礙 | 文字對比至少 4.5:1、完整鍵盤操作、清楚的焦點框；不只用顏色表達狀態 |

圖片原始檔在 [images](images)：`og-image.svg` 是社群分享圖，`architecture.svg` 是系統架構圖。修改後輸出 PNG，分享圖為 1200×630，放到 `idinvidal.Client/public/og-image.png`。

## 已定案的決定

**前台**
- 使用自訂 CSS，不使用 Bootstrap；後台使用 Bootstrap 5.3。
- 保留深色模式，不做輪播、技能百分比、站內搜尋與推薦語。
- 主視覺使用真實系統畫面，不使用 AI 人像或假畫面。首頁頁首是第一個有系統畫面的精選專案。
- 網站與 PDF 都不顯示技能自評等級，改以佐證專案數說明。
- 前台不放後台登入連結。
- 只公開已有驗證結果的改進紀錄。

**SEO**
- 標題格式為「頁名｜姓名 — 職稱」，職稱取自後台的「定位一句話」，因此應寫短。
- `robots.txt` 不可禁止 `/api/`，圖片與動態內容都由此提供。
- 後台改過內容後，伺服器改送沒有內文的 HTML，並由 `Hosting/PageMetadata.cs` 填入標題與描述。規則與前台 `core/seo.service.ts` 相同，修改時兩邊一起改。

**圖片**
- 上傳後一律重新編碼為 WebP，移除拍攝地點等資訊，並產生 800 與 1280 像素寬的小圖。寬度同時寫在 `Files/ImageProcessor.cs` 與前台 `shared/image-sizes.ts`。
- 圖片套件使用 SkiaSharp（MIT 授權）。

**安全**
- 公開 API 只能使用 `PublicDbContext`，只讀得到 `pub` 的檢視。新增公開欄位前，先確認內容可以公開。
- 後台頁面不壓縮，避免從大小推測出防偽權杖。
- 上傳檔不接受 SVG 與 HTML。

## 目前進度

| 項目 | 狀態 |
|---|---|
| 前台、後台、操作紀錄、帳號管理、PDF、聯絡表單 | 完成 |
| 前台 SEO、載入速度、壓縮、圖片處理 | 完成 |
| 草稿自動儲存 | 有資料表 `ContentDraft` 與轉換程式，後台還沒接上 |
| 草稿預覽 | 還沒開始 |
| 履歷 JSON 匯入 | 有格式、檢查與範例，還沒有上傳頁面 |

## 待辦

1. **在本機 SQL Server 執行完整的後端測試**。圖片處理、頁面標題、壓縮與技能顯示完成後，只跑過不需要資料庫的測試；`EvidenceTests` 與 `PdfTests` 已依新行為修改，但還沒執行過。
2. 實際登入後台上傳圖片、公開專案，並檢查前台。
3. 填入真實履歷內容，先準備 2 到 3 個工作專案。
4. 測試通過後，將 `feature/audit-log-and-frontend` 合併到 `main`。
5. 需要更新資料庫的項目，建議合併成一次 Migration：
   - 新增「適合情境、工作方式、不適合的範圍」三種內容。
   - 在公開檢視加入更新時間，讓 `sitemap.xml` 提供 `lastmod`。
6. 完成草稿自動儲存、匯入頁面與草稿預覽。個人資料沒有公開開關，匯入後會立即公開，建議只在尚未建立個人資料時匯入。
7. 上線前決定正式網域與是否使用 `www`，並設定 `Site:BaseUrl`。
8. 尚未測試：真實手機、報讀器、LINE 與 Facebook 分享預覽、IIS 上的壓縮。

存放庫目前是 Private。改為公開前，請先確認提交紀錄中的 Email 可以公開。
