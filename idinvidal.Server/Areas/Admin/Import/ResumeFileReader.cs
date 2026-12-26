using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using idinvidal.Server.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace idinvidal.Server.Areas.Admin.Import;

/// <param name="File">有錯誤時為 null。</param>
public record ResumeReadResult(ResumeFile? File, List<string> Errors);

/// <summary>讀取並檢查匯入檔。只檢查檔案本身，不查詢資料庫中是否已有相同資料。</summary>
public static class ResumeFileReader
{
    private const string ExampleResource = "idinvidal.Server.Areas.Admin.Import.resume-example.json";

    /// <summary>不接受檔案填寫的欄位：由系統決定，或必須在後台確認。</summary>
    private static readonly HashSet<string> SystemFields =
    [
        nameof(ContentForm.RowVersion), nameof(ContentForm.ConfirmPublish), nameof(SortableForm.SortOrder),
        nameof(PublishableForm.IsPublished), nameof(SkillForm.CategoryId), nameof(ProjectItemForm.ProjectId),
        nameof(ProjectForm.ExperienceId),
    ];

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.Strict,
        // 欄位打錯字時回報，避免內容默默遺失
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { RemoveSystemFields } },
    };

    /// <summary>可直接修改使用的範例檔。</summary>
    public static Stream OpenExample() =>
        Assembly.GetExecutingAssembly().GetManifestResourceStream(ExampleResource)
        ?? throw new InvalidOperationException("找不到匯入範例檔。");

    public static async Task<ResumeReadResult> ReadAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        ResumeFile? file;
        try
        {
            file = await JsonSerializer.DeserializeAsync<ResumeFile>(stream, Options, cancellationToken);
        }
        catch (JsonException e)
        {
            return new ResumeReadResult(null, [Describe(e)]);
        }
        if (file is null)
        {
            return new ResumeReadResult(null, ["檔案沒有內容。"]);
        }

        var checker = new Checker();
        checker.Check(file);
        return checker.Errors.Count == 0 ? new ResumeReadResult(file, []) : new ResumeReadResult(null, checker.Errors);
    }

    private static string Describe(JsonException e)
    {
        var line = e.LineNumber is { } number ? $"第 {number + 1} 行" : "檔案";
        var path = e.Path is { Length: > 0 } and not "$" ? $"（{e.Path.TrimStart('$', '.')}）" : "";
        return $"{line}{path}無法讀取：請檢查 JSON 格式、欄位名稱與值的類型。日期格式為 2024-01-31。";
    }

    private static void RemoveSystemFields(JsonTypeInfo type)
    {
        for (var i = type.Properties.Count - 1; i >= 0; i--)
        {
            var property = type.Properties[i];
            var member = property.AttributeProvider as MemberInfo;
            if (member?.IsDefined(typeof(BindNeverAttribute), inherit: true) == true || SystemFields.Contains(member?.Name ?? ""))
            {
                type.Properties.RemoveAt(i);
            }
        }
    }

    private sealed class Checker
    {
        public List<string> Errors { get; } = [];

        public void Check(ResumeFile file)
        {
            if (file.Profile is not null)
            {
                Validate("個人資料", file.Profile);
            }

            Each("經歷", file.Experiences, x => x.CompanyName, (label, x) =>
            {
                // 換行會在後台被拆成多項
                ((ExperienceForm)x).Achievements = string.Join('\n', x.Achievements.Select(a => (a ?? "").ReplaceLineEndings(" ")));
                Validate(label, x);
            });

            Each("技能分類", file.SkillCategories, x => x.Name, (label, x) =>
            {
                Validate(label, x);
                Each($"{label}的技能", x.Skills, s => s.Name, (skillLabel, skill) =>
                {
                    skill.CategoryId = 0; // 寫入時才有編號，先通過必填檢查
                    Validate(skillLabel, skill);
                    CheckEnum(skillLabel, skill.Level);
                });
            });
            Unique("技能分類名稱", file.SkillCategories.Select(x => x?.Name));
            var skills = file.SkillCategories.SelectMany(x => x?.Skills ?? []).Select(x => x?.Name).ToList();
            Unique("技能名稱", skills);

            var companies = file.Experiences.Select(x => x?.CompanyName).ToList();
            Each("專案", file.Projects, x => x.Title, (label, x) =>
            {
                Validate(label, x);
                if (x.Experience is not null)
                {
                    Reference(label, "所屬經歷", x.Experience, companies);
                }
                Each($"{label}的技能", x.Skills, s => s.Name, (skillLabel, skill) =>
                {
                    Validate(skillLabel, skill);
                    Reference(label, "技能", skill.Name, skills);
                });
                Unique($"{label}的技能", x.Skills.Select(s => s?.Name));
                Each($"{label}的改進紀錄", x.Improvements, r => r.Title, (recordLabel, record) =>
                {
                    record.ProjectId = 0;
                    Validate(recordLabel, record);
                });
            });
            var slugs = file.Projects.Select(x => x?.Slug).ToList();
            Unique("專案網址代稱", slugs);

            Each("適合度與優點", file.Highlights, x => x.Title, (label, x) =>
            {
                Validate(label, x);
                CheckEnum(label, x.Type);
                if (x.Project is not null)
                {
                    Reference(label, "佐證專案", x.Project, slugs);
                }
            });
            Each("學歷", file.Educations, x => x.School, Validate);
            Each("證照", file.Certifications, x => x.Name, Validate);
            Each("語言", file.Languages, x => x.Name, Validate);
            Unique("語言", file.Languages.Select(x => x?.Name));
        }

        private void Each<T>(string label, List<T> items, Func<T, string> title, Action<string, T> check) where T : class
        {
            for (var i = 0; i < items.Count; i++)
            {
                // JSON 陣列中可能有 null
                if (items[i] is not { } item)
                {
                    Errors.Add($"{label}第 {i + 1} 筆沒有內容");
                    continue;
                }
                var name = title(item);
                check($"{label}第 {i + 1} 筆{(name.Length is > 0 and <= 100 ? $"「{name}」" : "")}", item);
                if (item is SortableForm sortable)
                {
                    sortable.SortOrder = i + 1;
                }
            }
        }

        private void Validate(string label, object item)
        {
            var results = new List<ValidationResult>();
            Validator.TryValidateObject(item, new ValidationContext(item), results, validateAllProperties: true);
            Errors.AddRange(results.Select(x => $"{label}：{x.ErrorMessage}"));
        }

        private void CheckEnum<T>(string label, T value) where T : struct, Enum
        {
            if (!Enum.IsDefined(value))
            {
                Errors.Add($"{label}：沒有「{value}」這個選項，可使用 {string.Join("、", Enum.GetNames<T>())}");
            }
        }

        /// <summary>資料庫比對名稱時不分大小寫，這裡採相同規則。</summary>
        private void Unique(string label, IEnumerable<string?> values) =>
            Errors.AddRange(values.Where(x => !string.IsNullOrWhiteSpace(x))
                .GroupBy(x => x!.Trim(), StringComparer.OrdinalIgnoreCase)
                .Where(x => x.Count() > 1)
                .Select(x => $"{label}「{x.Key}」重複"));

        private void Reference(string label, string field, string value, List<string?> targets)
        {
            var count = targets.Count(x => string.Equals(x, value, StringComparison.OrdinalIgnoreCase));
            if (value.Length > 0 && count != 1)
            {
                Errors.Add(count == 0
                    ? $"{label}：檔案中找不到{field}「{value}」"
                    : $"{label}：有 {count} 筆{field}都是「{value}」，無法判斷是哪一筆，請移除後在後台選擇");
            }
        }
    }
}
