using System.Collections;
using System.Reflection;
using System.Text.Json;
using idinvidal.Server.Areas.Admin.Drafts;
using idinvidal.Server.Areas.Admin.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace idinvidal.Tests;

/// <summary>不需要資料庫。</summary>
public class DraftContentTests
{
    /// <summary>後台的編輯表單，不含匯入檔專用的類別。</summary>
    public static TheoryData<Type> Forms() =>
        [.. typeof(ContentForm).Assembly.GetTypes()
            .Where(x => x.IsSubclassOf(typeof(ContentForm)) && !x.IsAbstract && x.Namespace == typeof(ContentForm).Namespace)];

    [Theory]
    [MemberData(nameof(Forms))]
    public void Every_submitted_field_survives(Type type)
    {
        var form = Activator.CreateInstance(type)!;
        var fields = type.GetProperties()
            .Where(x => x.GetCustomAttribute<BindNeverAttribute>() is null && x.PropertyType != typeof(IFormFile)
                        && x.Name is not (nameof(ContentForm.RowVersion) or nameof(ContentForm.ConfirmPublish)))
            .ToList();
        fields.ForEach(x => x.SetValue(form, Sample(x.PropertyType)));

        var restored = RoundTrip(type, form);

        foreach (var field in fields)
        {
            var (expected, actual) = (field.GetValue(form), field.GetValue(restored));
            if (expected is IEnumerable and not string)
            {
                Assert.Equivalent(expected, actual, strict: true);
            }
            else
            {
                Assert.Equal(expected, actual);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Forms))]
    public void Blank_form_can_be_saved(Type type) => Assert.IsType(type, RoundTrip(type, Activator.CreateInstance(type)!));

    [Fact]
    public void Confirmation_version_options_and_file_are_not_kept()
    {
        var json = DraftContent.Serialize(new DocumentForm
        {
            Title = "流程圖", ConfirmPublish = true, NeedsConfirm = true, RowVersion = [1], CurrentFileName = "a.pdf",
            ProjectOptions = [new SelectListItem("專案", "1")], File = new FormFile(Stream.Null, 0, 0, "File", "secret.pdf"),
        });

        using var document = JsonDocument.Parse(json);
        Assert.Equal(["Description", "IsPublished", "Kind", "ProjectId", "SortOrder", "Title"],
            document.RootElement.EnumerateObject().Select(x => x.Name).Order());
        // 中文保持可讀，方便在資料庫中查看
        Assert.Contains("流程圖", json);
    }

    [Fact]
    public void Old_draft_with_removed_or_missing_fields_can_be_opened()
    {
        var form = DraftContent.Deserialize<HighlightForm>("""{"Title":"標題","RemovedField":1}""");
        Assert.Equal("標題", form.Title);
        Assert.Equal("", form.Description);
    }

    private static object RoundTrip(Type type, object form)
    {
        var json = Call(nameof(DraftContent.Serialize), form);
        return Call(nameof(DraftContent.Deserialize), json);

        object Call(string method, object argument) =>
            typeof(DraftContent).GetMethod(method)!.MakeGenericMethod(type).Invoke(null, [argument])!;
    }

    private static object Sample(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        return type switch
        {
            _ when type == typeof(string) => "第一行\r\n<b>\"第二行\"</b>",
            _ when type == typeof(int) => 7,
            _ when type == typeof(short) => (short)2020,
            _ when type == typeof(bool) => true,
            _ when type == typeof(DateOnly) => new DateOnly(2024, 2, 29),
            _ when type.IsEnum => Enum.GetValues(type).Cast<object>().Last(),
            _ when type == typeof(List<ProjectSkillInput>) => new List<ProjectSkillInput>
            {
                new() { SkillId = 3, Selected = true, EvidenceNote = "說明" },
                new() { SkillId = 4 },
            },
            _ when type == typeof(List<JobLinkProjectInput>) => new List<JobLinkProjectInput>
            {
                new() { ProjectId = 3, Selected = true, SortOrder = 1 },
                new() { ProjectId = 4 },
            },
            _ => throw new NotSupportedException($"請為 {type} 加上測試值"),
        };
    }
}
