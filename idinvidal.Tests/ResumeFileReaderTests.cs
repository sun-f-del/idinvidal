using System.Text;
using System.Text.Json;
using idinvidal.Server.Areas.Admin.Import;
using idinvidal.Server.Areas.Admin.Models;

namespace idinvidal.Tests;

/// <summary>不需要資料庫。</summary>
public class ResumeFileReaderTests
{
    [Fact]
    public async Task Example_is_valid_and_covers_every_field()
    {
        await using var example = ResumeFileReader.OpenExample();
        var (file, errors) = await ResumeFileReader.ReadAsync(example);

        Assert.Empty(errors);
        Assert.NotNull(file!.Profile);
        var experience = Assert.Single(file.Experiences);
        Assert.Equal(experience.Achievements, experience.AchievementLines());
        Assert.Equal([1, 2], file.SkillCategories[0].Skills.Select(x => x.SortOrder));
        Assert.Equal("SQL Server", Assert.Single(file.Projects[0].Skills).Name);
        Assert.Single(file.Projects[0].Improvements);
        Assert.Equal("clinic-booking", file.Highlights[0].Project);
        Assert.False(file.Projects[0].IsPublished);

        // 表單新增欄位時，提醒同步更新範例
        await using var again = ResumeFileReader.OpenExample();
        using var json = await JsonDocument.ParseAsync(again, new() { CommentHandling = JsonCommentHandling.Skip });
        AssertFields<ProfileForm>(json.RootElement.GetProperty("profile"));
        AssertFields<ExperienceImport>(json.RootElement.GetProperty("experiences")[0]);
        AssertFields<ProjectImport>(json.RootElement.GetProperty("projects")[0]);
        AssertFields<ImprovementForm>(json.RootElement.GetProperty("projects")[0].GetProperty("improvements")[0]);
        AssertFields<SkillForm>(json.RootElement.GetProperty("skillCategories")[0].GetProperty("skills")[0]);
        AssertFields<HighlightImport>(json.RootElement.GetProperty("highlights")[0]);
        AssertFields<EducationForm>(json.RootElement.GetProperty("educations")[0]);
        AssertFields<CertificationForm>(json.RootElement.GetProperty("certifications")[0]);
        AssertFields<LanguageForm>(json.RootElement.GetProperty("languages")[0]);
    }

    [Theory]
    [InlineData("", "無法讀取")]
    [InlineData("null", "檔案沒有內容")]
    [InlineData("{\n  \"educations\": [\n    { \"scool\": \"x\" }\n  ]\n}", "第 3 行")]
    [InlineData("""{"projects":[{"startDate":"2024/01/01"}]}""", "projects[0].startDate")]
    [InlineData("""{"experiences":null}""", "無法讀取")]
    [InlineData("""{"educations":[null]}""", "學歷第 1 筆沒有內容")]
    [InlineData("""{"projects":[{"isPublished":true}]}""", "無法讀取")]
    [InlineData("""{"projects":[{"skills":[{"skillId":1}]}]}""", "無法讀取")]
    [InlineData("""{"languages":[{"name":"英文"}]}""", "語言第 1 筆「英文」：請輸入程度")]
    [InlineData("""{"languages":[{"name":"English","level":"a"},{"name":"english","level":"b"}]}""", "語言「English」重複")]
    [InlineData("""{"skillCategories":[{"name":"a","skills":[{"name":"C#","level":9}]}]}""", "可使用 Basic、Proficient、Expert")]
    [InlineData("""{"skillCategories":[{"name":"a","skills":[{"name":"C#"}]},{"name":"b","skills":[{"name":"c#"}]}]}""", "技能名稱「C#」重複")]
    [InlineData("""{"highlights":[{"title":"a","description":"b","project":"none"}]}""", "檔案中找不到佐證專案「none」")]
    [InlineData("""{"educations":[{"school":"a","major":"b","startDate":"2024-01-01","endDate":"2023-01-01"}]}""", "結束日期不能早於開始日期")]
    public async Task Problems_are_explained(string json, string expected)
    {
        var (file, errors) = await ReadAsync(json);
        Assert.Null(file);
        Assert.Contains(errors, x => x.Contains(expected));
    }

    [Fact]
    public async Task All_problems_are_reported_together()
    {
        var (_, errors) = await ReadAsync("""
            {"experiences":[{"companyName":"甲","displayName":"甲","jobTitle":"a","summary":"b","startDate":"2020-01-01"},
                            {"companyName":"甲","displayName":"甲","jobTitle":"a","summary":"b","startDate":"2021-01-01"}],
             "projects":[{"title":"系統","slug":"Bad Slug","role":"a","summary":"b","problem":"c","solution":"d","result":"e",
                          "startDate":"2020-01-01","experience":"甲","skills":[{"name":"Go"}]}]}
            """);
        Assert.Contains(errors, x => x.StartsWith("專案第 1 筆「系統」：網址代稱只能使用"));
        Assert.Contains(errors, x => x.Contains("有 2 筆所屬經歷都是「甲」"));
        Assert.Contains(errors, x => x.Contains("找不到技能「Go」"));
        Assert.Equal(3, errors.Count);
    }

    [Fact]
    public async Task Line_breaks_do_not_split_an_achievement()
    {
        var (file, _) = await ReadAsync("""
            {"experiences":[{"companyName":"甲","displayName":"甲","jobTitle":"a","summary":"b","startDate":"2020-01-01",
                             "achievements":["第一行\n第二行","另一項"]}]}
            """);
        Assert.Equal(["第一行 第二行", "另一項"], file!.Experiences[0].AchievementLines());
    }

    private static void AssertFields<T>(JsonElement example)
    {
        string[] system = ["RowVersion", "ConfirmPublish", "NeedsConfirm", "SortOrder", "IsPublished", "CategoryId", "ProjectId", "ExperienceId"];
        var expected = typeof(T).GetProperties().Select(x => x.Name).Distinct()
            .Except(system).Where(x => !x.EndsWith("Options")).Select(JsonNamingPolicy.CamelCase.ConvertName);
        Assert.Equal(expected.Order(), example.EnumerateObject().Select(x => x.Name).Order());
    }

    private static Task<ResumeReadResult> ReadAsync(string json) =>
        ResumeFileReader.ReadAsync(new MemoryStream(Encoding.UTF8.GetBytes(json)));
}
