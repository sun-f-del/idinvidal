-- 示範資料：全部為虛構內容，只供本機開發查看畫面，請勿用於正式環境。
-- 只有在資料庫完全沒有內容時才會寫入。
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF EXISTS (SELECT 1 FROM dbo.Profile) OR EXISTS (SELECT 1 FROM dbo.Experience)
   OR EXISTS (SELECT 1 FROM dbo.Project) OR EXISTS (SELECT 1 FROM dbo.SkillCategory)
    THROW 50000, N'資料庫已有內容，未寫入示範資料。', 1;

BEGIN TRANSACTION;
DECLARE @now datetime2(0) = SYSUTCDATETIME(), @exp int, @proj int, @cat int, @skill int;

INSERT dbo.Profile (Id, FullName, Headline, Summary, Location, CreatedAt, UpdatedAt)
VALUES (1, N'王示範', N'【示範】專注後端與資料庫的 .NET 工程師', N'【示範】這裡是個人摘要。', N'台北市', @now, @now);

INSERT dbo.Experience (CompanyName, DisplayName, JobTitle, StartDate, EndDate, Summary, SortOrder, IsPublished, CreatedAt, UpdatedAt)
VALUES (N'示範股份有限公司', N'某醫療業公司', N'後端工程師', '2021-03-01', NULL, N'【示範】負責內部系統開發與維護。', 1, 1, @now, @now);
SET @exp = SCOPE_IDENTITY();

INSERT dbo.ExperienceAchievement (ExperienceId, Description, SortOrder, CreatedAt, UpdatedAt)
VALUES (@exp, N'【示範】第一項量化成果。', 1, @now, @now), (@exp, N'【示範】第二項量化成果。', 2, @now, @now);

INSERT dbo.Project (Slug, Title, ClientName, Role, Summary, Problem, Solution, Result, StartDate, EndDate, IsFeatured, ExperienceId, SortOrder, IsPublished, CreatedAt, UpdatedAt)
VALUES ('demo-booking', N'【示範】預約系統', N'示範客戶', N'後端開發', N'【示範】線上預約與排程管理。', N'【示範】原本以人工登記，容易重複預約。',
        N'【示範】以交易與唯一索引避免重複預約。', N'【示範】重複預約的情況消失。', '2023-01-01', '2023-08-31', 1, @exp, 1, 1, @now, @now);
SET @proj = SCOPE_IDENTITY();

INSERT dbo.SkillCategory (Name, SortOrder, CreatedAt, UpdatedAt) VALUES (N'資料庫', 1, @now, @now);
SET @cat = SCOPE_IDENTITY();
INSERT dbo.Skill (CategoryId, Name, Level, StartedYear, SortOrder, IsPublished, CreatedAt, UpdatedAt)
VALUES (@cat, N'SQL Server', 2, 2021, 1, 1, @now, @now);
SET @skill = SCOPE_IDENTITY();
INSERT dbo.ProjectSkill (ProjectId, SkillId, EvidenceNote) VALUES (@proj, @skill, N'【示範】索引設計與交易控制。');

INSERT dbo.ImprovementRecord (ProjectId, Title, RecordedDate, Problem, Cause, Action, Verification, SortOrder, IsPublished, CreatedAt, UpdatedAt)
VALUES (@proj, N'【示範】預約列表變快', '2023-06-01', N'【示範】列表載入緩慢。', N'【示範】查詢條件沒有適合的索引。',
        N'【示範】新增複合索引。', N'【示範】以相同資料量測，確認時間縮短。', 1, 1, @now, @now);

INSERT dbo.ProfileHighlight (Type, Title, Description, ProjectId, SortOrder, IsPublished, CreatedAt, UpdatedAt)
VALUES (1, N'【示範】後端工程師', N'【示範】適合以資料為核心的系統。', NULL, 1, 1, @now, @now),
       (3, N'【示範】重視資料正確性', N'【示範】從資料庫層防止錯誤。', @proj, 1, 1, @now, @now);

INSERT dbo.Education (School, Major, Degree, StartDate, EndDate, SortOrder, IsPublished, CreatedAt, UpdatedAt)
VALUES (N'【示範】大學', N'資訊工程學系', N'學士', '2014-09-01', '2018-06-30', 1, 1, @now, @now);
INSERT dbo.Certification (Name, Issuer, IssuedDate, SortOrder, IsPublished, CreatedAt, UpdatedAt)
VALUES (N'【示範】資料庫證照', N'【示範】發證單位', '2022-05-01', 1, 1, @now, @now);
INSERT dbo.LanguageSkill (Name, Level, SortOrder, IsPublished, CreatedAt, UpdatedAt)
VALUES (N'中文', N'母語', 1, 1, @now, @now), (N'英文', N'【示範】TOEIC 750', 2, 1, @now, @now);
COMMIT;
