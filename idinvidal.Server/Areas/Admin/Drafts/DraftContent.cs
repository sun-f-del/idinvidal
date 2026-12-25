using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using idinvidal.Server.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace idinvidal.Server.Areas.Admin.Drafts;

/// <summary>
/// 表單與草稿 JSON（ContentDraft.Content）的互轉。內容不需要通過驗證，因此可以保存填到一半的表單。
/// 表單新增欄位時會自動納入；欄位改名或移除後，舊草稿中對應的值會被忽略。
/// </summary>
public static class DraftContent
{
    private static readonly JsonSerializerOptions Options = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { RemoveExcluded } },
    };

    public static string Serialize<TForm>(TForm form) where TForm : ContentForm => JsonSerializer.Serialize(form, Options);

    /// <summary>還原後 RowVersion 為 null，由呼叫端填入草稿的 BaseRowVersion。</summary>
    public static TForm Deserialize<TForm>(string json) where TForm : ContentForm =>
        JsonSerializer.Deserialize<TForm>(json, Options) ?? throw new JsonException("草稿內容是空的。");

    private static void RemoveExcluded(JsonTypeInfo type)
    {
        for (var i = type.Properties.Count - 1; i >= 0; i--)
        {
            if (IsExcluded(type.Properties[i]))
            {
                type.Properties.RemoveAt(i);
            }
        }
    }

    private static bool IsExcluded(JsonPropertyInfo property) =>
        // 下拉選單等不由表單送出的資料
        property.AttributeProvider?.IsDefined(typeof(BindNeverAttribute), inherit: true) == true
        // 檔案無法存成 JSON，必須重新選擇
        || typeof(IFormFile).IsAssignableFrom(property.PropertyType)
        // 版本另存欄位；公開確認只對當次的內容有效，不可沿用
        || property.Name is nameof(ContentForm.RowVersion) or nameof(ContentForm.ConfirmPublish);
}
